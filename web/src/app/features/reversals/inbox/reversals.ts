import { ChangeDetectionStrategy, Component, computed, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { SelectButtonModule } from '@openng/optimus-ui/selectbutton';
import { TagModule } from '@openng/optimus-ui/tag';
import { Observable, forkJoin, map, of, switchMap } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Page, PageRequest } from '@/app/core/api/page';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashState } from '@/app/core/cash/cash-state';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { DiningTable, TablesApi } from '@/app/features/catalog/tables/tables-api';
import { UsersApi } from '@/app/features/identity/users/users-api';
import { Sale, SalesApi } from '@/app/features/sales/sales-api';
import { Confirm } from '@/app/shared/confirm/confirm';
import { formatMoney } from '@/app/shared/format/format';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { Adjustment, AdjustmentsApi, ReversalStatus } from '../adjustments-api';
import { ADJUSTMENT_TYPES, REVERSAL_STATUSES, adjustmentTarget, canCancel } from '../reversal-labels';

/** Una solicitud con lo que se muestra de su venta (RU-06-11). */
interface AdjustmentRow {
    adjustment: Adjustment;
    sale: Sale;
    saleName: string;
    target: string;
    /** Solo ADMIN puede consultar los usuarios. */
    requester: string | null;
}

type StatusFilter = ReversalStatus | 'ALL';

const STATUS_FILTERS: { value: StatusFilter; label: string }[] = [
    { value: 'PENDING', label: 'Pendientes' },
    { value: 'CONFIRMED', label: 'Confirmadas' },
    { value: 'CANCELLED', label: 'Canceladas' },
    { value: 'ALL', label: 'Todas' }
];

/** Bandeja de solicitudes, que empieza por las pendientes, con su confirmación y cancelación. */
@Component({
    selector: 'app-reversals',
    imports: [FormsModule, RouterLink, ButtonModule, SelectButtonModule, TagModule, DateTimePipe, MoneyPipe, PagedTable],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <h1 class="text-2xl!">Anulaciones y reintegros</h1>

        <p-selectbutton [ngModel]="status()" (ngModelChange)="status.set($event)" [options]="statusFilters" optionLabel="label" optionValue="value" [allowEmpty]="false" ariaLabel="Estado" class="inline-flex! flex-wrap mb-4 [&>*]:min-h-[44px]" />

        <app-paged-table [source]="source()" emptyMessage="No hay solicitudes para mostrar.">
            <ng-template #columns>
                <tr>
                    <th>Venta</th>
                    <th>Solicitud</th>
                    <th class="text-right!">Importe</th>
                    <th>Solicitada</th>
                    <th class="text-right!">Acciones</th>
                </tr>
            </ng-template>
            <ng-template #row let-row>
                <tr>
                    <td>
                        <a class="inline-flex flex-col justify-center min-h-[44px] text-primary" [routerLink]="['/sales', row.sale.id]">
                            <span class="whitespace-nowrap">{{ row.saleName }}</span>
                            <small>#{{ row.sale.id }}</small>
                        </a>
                    </td>
                    <td>
                        <div class="flex flex-wrap items-center gap-2">
                            <span class="font-medium break-words">{{ typeName(row) }} · {{ row.target }}</span>
                            <p-tag [value]="statusOf(row).label" [severity]="statusOf(row).severity" />
                        </div>
                        <div class="break-words whitespace-pre-line">{{ row.adjustment.reason }}</div>
                        @if (row.adjustment.restock) {
                            <small class="text-muted-color">Repone stock</small>
                        }
                    </td>
                    <td class="text-right! whitespace-nowrap font-medium">{{ row.adjustment.amount | money }}</td>
                    <td>
                        {{ row.adjustment.createdAt | dateTime }}
                        @if (row.requester) {
                            <small class="block mt-1 text-muted-color break-all">{{ row.requester }}</small>
                        }
                    </td>
                    <td>
                        <div class="flex flex-wrap justify-end gap-2">
                            @if (isAdmin() && row.adjustment.status === 'PENDING') {
                                <p-button label="Confirmar" icon="pi pi-check" styleClass="min-h-[44px]" [loading]="busy() === row.adjustment.id" [disabled]="busy() !== null" (onClick)="confirmRequest(row)" />
                            }
                            @if (cancellable(row)) {
                                <p-button label="Cancelar" severity="danger" [text]="true" styleClass="min-h-[44px]" [disabled]="busy() !== null" (onClick)="cancelRequest(row)" />
                            }
                        </div>
                    </td>
                </tr>
            </ng-template>
        </app-paged-table>
    </div>`
})
export class Reversals {
    private readonly api = inject(AdjustmentsApi);
    private readonly salesApi = inject(SalesApi);
    private readonly tablesApi = inject(TablesApi);
    private readonly usersApi = inject(UsersApi);
    private readonly session = inject(SessionStore);
    private readonly cash = inject(CashState);
    private readonly confirm = inject(Confirm);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);
    private readonly router = inject(Router);

    private readonly table = viewChild(PagedTable);

    protected readonly statusFilters = STATUS_FILTERS;

    protected readonly status = signal<StatusFilter>('PENDING');

    /** La solicitud que se está confirmando o cancelando (RU-G-04). */
    protected readonly busy = signal<number | null>(null);

    protected readonly isAdmin = computed(() => this.session.user()?.role === 'ADMIN');

    protected readonly source = computed(() => {
        const status = this.status();
        const admin = this.isAdmin();

        return (request: PageRequest) => this.api.list(request, status === 'ALL' ? null : status).pipe(switchMap((page) => this.describe(page, admin)));
    });

    protected typeName(row: AdjustmentRow): string {
        return ADJUSTMENT_TYPES[row.adjustment.adjustmentType];
    }

    protected statusOf(row: AdjustmentRow) {
        return REVERSAL_STATUSES[row.adjustment.status];
    }

    protected cancellable(row: AdjustmentRow): boolean {
        return canCancel(row.adjustment, this.session.user());
    }

    protected async confirmRequest(row: AdjustmentRow): Promise<void> {
        const completed = row.sale.status === 'COMPLETED';

        // Sin caja abierta no se corrige una venta completada: se avisa antes de confirmar (RU-06-09).
        if (completed && this.cash.session() === null) {
            await this.offerCash();
            return;
        }

        const effect = completed ? `Se asentará en la caja abierta${row.adjustment.restock ? ' y se repondrá el stock' : ''}.` : `Se descontará del saldo de la venta${row.adjustment.restock ? ' y el stock se repondrá al completarla' : ''}.`;

        await this.run(row, {
            header: 'Confirmar solicitud',
            message: `Se confirmará: ${this.detail(row)}. ${effect} No se puede deshacer. ¿Confirmarla?`,
            acceptLabel: 'Confirmar',
            request: () => this.api.confirm(row.adjustment.id),
            success: 'Solicitud confirmada',
            failure: 'No se confirmó la solicitud'
        });
    }

    protected async cancelRequest(row: AdjustmentRow): Promise<void> {
        await this.run(row, {
            header: 'Cancelar solicitud',
            message: `Se cancelará la solicitud: ${this.detail(row)}. ¿Cancelarla?`,
            acceptLabel: 'Cancelar solicitud',
            danger: true,
            request: () => this.api.cancel(row.adjustment.id),
            success: 'Solicitud cancelada',
            failure: 'No se canceló la solicitud'
        });
    }

    /** Confirma en pantalla, envía una vez y relee la bandeja y la caja, haya salido bien o mal (RU-G-05). */
    private async run(row: AdjustmentRow, action: { header: string; message: string; acceptLabel: string; danger?: boolean; request: () => Observable<Adjustment>; success: string; failure: string }): Promise<void> {
        if (this.busy() !== null) {
            return;
        }

        this.busy.set(row.adjustment.id);

        if (!(await this.confirm.ask(action))) {
            this.busy.set(null);
            return;
        }

        action.request().subscribe({
            // El importe que devuelve la API puede diferir del solicitado: se recalcula al confirmar.
            next: (adjustment) => {
                this.notifier.success(action.success, `${this.detail({ ...row, adjustment })}.`);
                this.refresh();
            },
            error: (error: ApiError) => {
                this.refresh();

                if (error.code === 'cash.session_required') {
                    void this.offerCash();
                } else if (!error.isUnavailable) {
                    // La falta de respuesta ya la avisó el interceptor.
                    this.notifier.warn(action.failure, error.message);
                }
            }
        });
    }

    private refresh(): void {
        this.busy.set(null);
        this.table()?.reload();
        this.cash.reload();
    }

    private detail(row: AdjustmentRow): string {
        return `${this.typeName(row)} · ${row.target}, ${row.saleName} (venta #${row.sale.id}), por ${formatMoney(row.adjustment.amount, this.settings.currency())}`;
    }

    private async offerCash(): Promise<void> {
        this.cash.reload();

        const accepted = await this.confirm.ask({
            header: 'La caja está cerrada',
            message: 'Para confirmar una corrección de una venta completada, primero hay que abrir la caja. ¿Ir a abrirla?',
            acceptLabel: 'Abrir caja'
        });

        if (accepted) {
            void this.router.navigate(['/cash']);
        }
    }

    /** Completa cada solicitud con su venta, la mesa y, para ADMIN, quién la pidió. */
    private describe(page: Page<Adjustment>, admin: boolean): Observable<Page<AdjustmentRow>> {
        const saleIds = [...new Set(page.items.map((adjustment) => adjustment.saleId))];

        if (saleIds.length === 0) {
            return of({ items: [], total: page.total });
        }

        return forkJoin({
            sales: forkJoin(saleIds.map((id) => this.salesApi.get(id))),
            tables: this.tablesApi.all(),
            users: admin ? this.usersApi.all() : of([])
        }).pipe(
            map(({ sales, tables, users }) => ({
                total: page.total,
                items: page.items.map((adjustment) => {
                    // Se pidió la venta de cada solicitud de la página.
                    const sale = sales.find((candidate) => candidate.id === adjustment.saleId)!;

                    return {
                        adjustment,
                        sale,
                        saleName: saleName(sale, tables),
                        target: adjustmentTarget(adjustment, sale.items),
                        requester: users.find((user) => user.id === adjustment.createdByUserId)?.email ?? null
                    };
                })
            }))
        );
    }
}

function saleName(sale: Sale, tables: DiningTable[]): string {
    if (sale.saleType === 'DIRECT') {
        return 'Venta directa';
    }

    const table = tables.find((candidate) => candidate.id === sale.tableId);

    return table ? `Mesa ${table.tableNumber}` : 'Venta de mesa';
}
