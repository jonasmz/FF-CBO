import { ChangeDetectionStrategy, Component, computed, inject, input, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { ApiError } from '@/app/core/api/api-error';
import { PageRequest } from '@/app/core/api/page';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashState } from '@/app/core/cash/cash-state';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { PaymentMethod, PaymentMethodsApi } from '@/app/features/catalog/payment-methods/payment-methods-api';
import { Confirm } from '@/app/shared/confirm/confirm';
import { formatMoney } from '@/app/shared/format/format';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { Refund, RefundsApi } from '../refunds-api';
import { REVERSAL_STATUSES, canCancel, refundTarget } from '../reversal-labels';
import { InboxSupport, RequestRow, StatusFilter } from './inbox-support';
import { RefundConfirmDialog } from './refund-confirm-dialog';
import { SaleLink } from './request-cells';

type RefundRow = RequestRow<Refund>;

/** Bandeja de reintegros, con su confirmación y cancelación. */
@Component({
    selector: 'app-refund-inbox',
    imports: [ButtonModule, TagModule, DateTimePipe, MoneyPipe, PagedTable, RefundConfirmDialog, SaleLink],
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
                            <span class="font-medium break-words">{{ target(row) }}</span>
                            <p-tag [value]="statusOf(row).label" [severity]="statusOf(row).severity" />
                        </div>
                        <div class="break-words whitespace-pre-line">{{ row.request.reason }}</div>
                        @if (restocks(row)) {
                            <small class="text-muted-color">Repone stock</small>
                        }
                    </td>
                    <td class="text-right! whitespace-nowrap font-medium">{{ row.request.totalAmount | money }}</td>
                    <td>
                        {{ row.request.createdAt | dateTime }}
                        @if (row.requester) {
                            <small class="block mt-1 text-muted-color break-all">{{ row.requester }}</small>
                        }
                    </td>
                    <td>
                        <div class="flex flex-wrap justify-end gap-2">
                            @if (canConfirm() && row.request.status === 'PENDING') {
                                <p-button label="Confirmar" icon="pi pi-check" styleClass="min-h-[44px]" [loading]="busy() === row.request.id" [disabled]="busy() !== null" (onClick)="open(row)" />
                            }
                            @if (cancellable(row)) {
                                <p-button label="Cancelar" severity="danger" [text]="true" styleClass="min-h-[44px]" [disabled]="busy() !== null" (onClick)="cancel(row)" />
                            }
                        </div>
                    </td>
                </tr>
            </ng-template>
        </app-paged-table>

        @if (confirming(); as pending) {
            <app-refund-confirm-dialog [refund]="pending.row.request" [detail]="detail(pending.row)" [methods]="pending.methods" (closed)="confirming.set(null)" (changed)="refresh()" />
        }`
})
export class RefundInbox {
    private readonly api = inject(RefundsApi);
    private readonly paymentMethodsApi = inject(PaymentMethodsApi);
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

    /** El reintegro que se está preparando para confirmar o cancelando (RU-G-04). */
    protected readonly busy = signal<number | null>(null);

    protected readonly confirming = signal<{ row: RefundRow; methods: PaymentMethod[] } | null>(null);


    protected readonly source = computed(() => {
        const status = this.status();

        return (request: PageRequest) => this.support.describe(this.api.list(request, status === 'ALL' ? null : status));
    });

    protected target(row: RefundRow): string {
        return refundTarget(row.request, row.sale.items);
    }

    protected restocks(row: RefundRow): boolean {
        return row.request.items.some((item) => item.restock);
    }

    protected statusOf(row: RefundRow) {
        return REVERSAL_STATUSES[row.request.status];
    }

    protected cancellable(row: RefundRow): boolean {
        return canCancel(row.request, this.session.user());
    }

    protected detail(row: RefundRow): string {
        return `Reintegro · ${this.target(row)}, ${row.saleName} (venta #${row.sale.id}), por ${formatMoney(row.request.totalAmount, this.settings.currency())}`;
    }

    /** Lee los medios vigentes antes de pedir las devoluciones. */
    protected async open(row: RefundRow): Promise<void> {
        if (this.busy() !== null) {
            return;
        }

        // Un reintegro siempre sale de la caja: se avisa antes de confirmar (RU-06-09).
        if (this.cash.session() === null) {
            await this.support.offerCash();
            return;
        }

        this.busy.set(row.request.id);
        this.paymentMethodsApi.all().subscribe({
            next: (methods) => {
                this.busy.set(null);
                this.confirming.set({ row, methods: methods.filter((method) => method.isActive) });
            },
            error: (error: ApiError) => {
                this.busy.set(null);

                if (!error.isUnavailable) {
                    this.notifier.warn('No se pudieron leer los medios de pago', error.message);
                }
            }
        });
    }

    protected async cancel(row: RefundRow): Promise<void> {
        if (this.busy() !== null) {
            return;
        }

        const detail = this.detail(row);

        this.busy.set(row.request.id);

        if (!(await this.confirm.ask({ header: 'Cancelar solicitud', message: `Se cancelará la solicitud: ${detail}. ¿Cancelarla?`, acceptLabel: 'Cancelar solicitud', danger: true }))) {
            this.busy.set(null);
            return;
        }

        this.api.cancel(row.request.id).subscribe({
            next: () => {
                this.notifier.success('Solicitud cancelada', `${detail}.`);
                this.refresh();
            },
            error: (error: ApiError) => {
                this.refresh();

                // La falta de respuesta ya la avisó el interceptor.
                if (!error.isUnavailable) {
                    this.notifier.warn('No se canceló la solicitud', error.message);
                }
            }
        });
    }

    protected refresh(): void {
        this.busy.set(null);
        this.table()?.reload();
        this.cash.reload();
    }
}
