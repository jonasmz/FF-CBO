import { ChangeDetectionStrategy, Component, computed, inject, input, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { Observable } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { PageRequest } from '@/app/core/api/page';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashState } from '@/app/core/cash/cash-state';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Confirm } from '@/app/shared/confirm/confirm';
import { formatMoney } from '@/app/shared/format/format';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { Adjustment, AdjustmentsApi } from '../adjustments-api';
import { ADJUSTMENT_TYPES, REVERSAL_STATUSES, adjustmentTarget, canCancel } from '../reversal-labels';
import { InboxSupport, RequestRow, StatusFilter } from './inbox-support';
import { SaleLink } from './request-cells';

type AdjustmentRow = RequestRow<Adjustment>;

/** Bandeja de ajustes, con su confirmación y cancelación. */
@Component({
    selector: 'app-adjustment-inbox',
    imports: [ButtonModule, TagModule, DateTimePipe, MoneyPipe, PagedTable, SaleLink],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-paged-table [source]="source()" emptyMessage="No hay solicitudes para mostrar.">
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
                    <app-sale-link [saleId]="row.sale.id" [name]="row.saleName" />
                </td>
                <td>
                    <div class="flex flex-wrap items-center gap-2">
                        <span class="font-medium break-words">{{ typeName(row) }} · {{ target(row) }}</span>
                        <p-tag [value]="statusOf(row).label" [severity]="statusOf(row).severity" />
                    </div>
                    <div class="break-words whitespace-pre-line">{{ row.request.reason }}</div>
                    @if (row.request.restock) {
                        <small class="text-muted-color">Repone stock</small>
                    }
                </td>
                <td class="text-right! whitespace-nowrap font-medium">{{ row.request.amount | money }}</td>
                <td>
                    {{ row.request.createdAt | dateTime }}
                    @if (row.requester) {
                        <small class="block mt-1 text-muted-color break-all">{{ row.requester }}</small>
                    }
                </td>
                <td>
                    <div class="flex flex-wrap justify-end gap-2">
                        @if (canConfirm() && row.request.status === 'PENDING') {
                            <p-button label="Confirmar" icon="pi pi-check" styleClass="min-h-[44px]" [loading]="busy() === row.request.id" [disabled]="busy() !== null" (onClick)="confirmRequest(row)" />
                        }
                        @if (cancellable(row)) {
                            <p-button label="Cancelar" severity="danger" [text]="true" styleClass="min-h-[44px]" [disabled]="busy() !== null" (onClick)="cancelRequest(row)" />
                        }
                    </div>
                </td>
            </tr>
        </ng-template>
    </app-paged-table>`
})
export class AdjustmentInbox {
    private readonly api = inject(AdjustmentsApi);
    private readonly support = inject(InboxSupport);
    private readonly session = inject(SessionStore);
    private readonly cash = inject(CashState);
    private readonly confirm = inject(Confirm);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    /** Con aprobación obligatoria, solo un ADMIN confirma. */
    protected readonly canConfirm = computed(() => !this.settings.requiresReversalApproval() || this.session.user()?.role === 'ADMIN');

    private readonly table = viewChild(PagedTable);

    readonly status = input.required<StatusFilter>();

    /** La solicitud que se está confirmando o cancelando (RU-G-04). */
    protected readonly busy = signal<number | null>(null);


    protected readonly source = computed(() => {
        const status = this.status();

        return (request: PageRequest) => this.support.describe(this.api.list(request, status === 'ALL' ? null : status));
    });

    protected target(row: AdjustmentRow): string {
        return adjustmentTarget(row.request, row.sale.items);
    }

    protected typeName(row: AdjustmentRow): string {
        return ADJUSTMENT_TYPES[row.request.adjustmentType];
    }

    protected statusOf(row: AdjustmentRow) {
        return REVERSAL_STATUSES[row.request.status];
    }

    protected cancellable(row: AdjustmentRow): boolean {
        return canCancel(row.request, this.session.user());
    }

    protected async confirmRequest(row: AdjustmentRow): Promise<void> {
        const completed = row.sale.status === 'COMPLETED';

        // Sin caja abierta no se corrige una venta completada: se avisa antes de confirmar (RU-06-09).
        if (completed && this.cash.session() === null) {
            await this.support.offerCash();
            return;
        }

        const effect = completed ? `Se asentará en la caja abierta${row.request.restock ? ' y se repondrá el stock' : ''}.` : `Se descontará del saldo de la venta${row.request.restock ? ' y el stock se repondrá al completarla' : ''}.`;

        await this.run(row, {
            header: 'Confirmar solicitud',
            message: `Se confirmará: ${this.detail(row)}. ${effect} No se puede deshacer. ¿Confirmarla?`,
            acceptLabel: 'Confirmar',
            request: () => this.api.confirm(row.request.id),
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
            request: () => this.api.cancel(row.request.id),
            success: 'Solicitud cancelada',
            failure: 'No se canceló la solicitud'
        });
    }

    /** Confirma en pantalla, envía una vez y relee la bandeja y la caja, haya salido bien o mal (RU-G-05). */
    private async run(row: AdjustmentRow, action: { header: string; message: string; acceptLabel: string; danger?: boolean; request: () => Observable<Adjustment>; success: string; failure: string }): Promise<void> {
        if (this.busy() !== null) {
            return;
        }

        this.busy.set(row.request.id);

        if (!(await this.confirm.ask(action))) {
            this.busy.set(null);
            return;
        }

        action.request().subscribe({
            // El importe que devuelve la API puede diferir del solicitado: se recalcula al confirmar.
            next: (adjustment) => {
                this.notifier.success(action.success, `${this.detail({ ...row, request: adjustment })}.`);
                this.refresh();
            },
            error: (error: ApiError) => {
                this.refresh();

                if (error.code === 'cash.session_required') {
                    void this.support.offerCash();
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
        return `${this.typeName(row)} · ${this.target(row)}, ${row.saleName} (venta #${row.sale.id}), por ${formatMoney(row.request.amount, this.settings.currency())}`;
    }
}
