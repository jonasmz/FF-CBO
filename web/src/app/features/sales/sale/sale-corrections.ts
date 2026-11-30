import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { ApiError } from '@/app/core/api/api-error';
import { SessionStore } from '@/app/core/auth/session-store';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Adjustment } from '@/app/features/reversals/adjustments-api';
import { ADJUSTMENT_TYPES, REVERSAL_STATUSES } from '@/app/features/reversals/reversal-labels';
import { Confirm } from '@/app/shared/confirm/confirm';
import { formatMoney, formatQuantity } from '@/app/shared/format/format';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { Sale } from '../sales-api';
import { SaleStore } from './sale-store';

/** Ajustes de la venta, con su solicitud y su cancelación. Confirmarlos no es de esta pantalla (RU-06-07). */
@Component({
    selector: 'app-sale-corrections',
    imports: [ButtonModule, TagModule, DateTimePipe, MoneyPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<h3 class="text-lg! mt-6! mb-2!">Correcciones</h3>

        @if (store.adjustments().length === 0) {
            <p class="text-muted-color my-2">Sin ajustes.</p>
        } @else {
            <ul class="list-none p-0 m-0">
                @for (adjustment of store.adjustments(); track adjustment.id) {
                    <li class="py-3 border-b border-surface">
                        <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-1">
                            <div class="flex flex-wrap items-center gap-2 min-w-0">
                                <span class="font-medium break-words">{{ types[adjustment.adjustmentType] }} · {{ target(adjustment) }}</span>
                                <p-tag [value]="statuses[adjustment.status].label" [severity]="statuses[adjustment.status].severity" />
                            </div>
                            <span class="font-medium whitespace-nowrap ml-auto">{{ adjustment.amount | money }}</span>
                        </div>
                        <div class="break-words whitespace-pre-line">{{ adjustment.reason }}</div>
                        <div class="flex flex-wrap items-center justify-between gap-2">
                            <span class="text-muted-color">
                                {{ adjustment.createdAt | dateTime }}
                                @if (adjustment.restock) {
                                    · Repone stock
                                }
                            </span>
                            @if (cancellable(adjustment)) {
                                <p-button
                                    label="Cancelar solicitud"
                                    severity="danger"
                                    [text]="true"
                                    styleClass="min-h-[44px]"
                                    class="ml-auto"
                                    [loading]="store.isPending('adjustment:' + adjustment.id)"
                                    [disabled]="store.busy() || confirming()"
                                    (onClick)="cancel(adjustment)"
                                />
                            }
                        </div>
                    </li>
                }
            </ul>
        }

        @if (sale().status !== 'CANCELLED' && sale().items.length > 0) {
            <p-button label="Solicitar ajuste" icon="pi pi-undo" [outlined]="true" styleClass="w-full min-h-[44px]" class="block mt-4" [disabled]="store.busy() || confirming()" (onClick)="request.emit()" />
        }`
})
export class SaleCorrections {
    private readonly session = inject(SessionStore);
    private readonly confirm = inject(Confirm);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    protected readonly store = inject(SaleStore);

    protected readonly types = ADJUSTMENT_TYPES;
    protected readonly statuses = REVERSAL_STATUSES;

    readonly sale = input.required<Sale>();

    readonly request = output<void>();

    protected readonly confirming = signal(false);

    protected target(adjustment: Adjustment): string {
        if (adjustment.saleItemId === null) {
            return 'Venta completa';
        }

        const name = this.sale().items.find((item) => item.id === adjustment.saleItemId)?.itemName ?? `Línea #${adjustment.saleItemId}`;

        return `${formatQuantity(adjustment.quantity!)} × ${name}`;
    }

    /** Pendiente, y de ADMIN o de quien la solicitó (RU-06-07). */
    protected cancellable(adjustment: Adjustment): boolean {
        const user = this.session.user();

        return adjustment.status === 'PENDING' && (user?.role === 'ADMIN' || user?.userId === adjustment.createdByUserId);
    }

    protected async cancel(adjustment: Adjustment): Promise<void> {
        if (this.confirming() || this.store.busy()) {
            return;
        }

        const detail = `${this.types[adjustment.adjustmentType]} · ${this.target(adjustment)} por ${formatMoney(adjustment.amount, this.settings.currency())}`;

        this.confirming.set(true);
        const accepted = await this.confirm.ask({
            header: 'Cancelar solicitud',
            message: `Se cancelará la solicitud: ${detail}. ¿Cancelarla?`,
            acceptLabel: 'Cancelar solicitud',
            danger: true
        });
        this.confirming.set(false);

        // Mientras se confirmaba, la pantalla pudo pasar a otra venta.
        if (!accepted || this.store.sale()?.id !== adjustment.saleId) {
            return;
        }

        this.store.cancelAdjustment(adjustment.id).subscribe({
            next: () => this.notifier.success('Solicitud cancelada', `${detail}.`),
            error: (error: ApiError) => {
                // La falta de respuesta ya la avisó el interceptor.
                if (!error.isUnavailable) {
                    this.notifier.warn('No se canceló la solicitud', error.message);
                }
            }
        });
    }
}
