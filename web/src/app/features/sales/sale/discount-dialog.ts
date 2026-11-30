import { ChangeDetectionStrategy, Component, computed, inject, output, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormGroup } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Discount, DiscountsApi } from '@/app/features/catalog/discounts/discounts-api';
import { formatLocalDate, formatMoney, formatQuantity } from '@/app/shared/format/format';
import { StateView } from '@/app/shared/state-view/state-view';
import { handleSaveFailure } from './dialog-failure';
import { SaleStore } from './sale-store';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/**
 * Descuentos activos que la venta todavía no tiene; tocar uno lo aplica. La vigencia la decide la API (RU-G-01).
 * Se crea cada vez que se abre.
 */
@Component({
    selector: 'app-discount-dialog',
    imports: [ButtonModule, ...APP_DIALOG, MessageModule, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Agregar descuento" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="applying() === null" [closeOnEscape]="applying() === null" [style]="{ width: 'min(28rem, 95vw)' }">
        <div class="flex flex-col gap-4">
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <app-state-view [loading]="!discounts.hasValue() && discounts.isLoading()" [error]="discounts.error()" [empty]="discounts.hasValue() && options().length === 0" emptyMessage="No hay descuentos para aplicar." (retry)="discounts.reload()">
                <ul class="flex flex-col gap-2 list-none p-0 m-0">
                    @for (option of options(); track option.discount.id) {
                        <li>
                            <button
                                type="button"
                                class="w-full min-h-[44px] flex flex-wrap items-center justify-between gap-x-4 gap-y-1 p-3 text-left rounded-lg border border-surface bg-transparent text-color cursor-pointer hover:bg-emphasis disabled:cursor-wait disabled:opacity-60"
                                [disabled]="applying() !== null"
                                [attr.aria-busy]="applying() === option.discount.id"
                                (click)="apply(option.discount)"
                            >
                                <span class="flex flex-col min-w-0">
                                    <span class="font-medium break-words">{{ option.discount.name }}</span>
                                    @if (option.validity) {
                                        <span class="text-muted-color">{{ option.validity }}</span>
                                    }
                                </span>
                                <span class="whitespace-nowrap">{{ option.value }}</span>
                            </button>
                        </li>
                    }
                </ul>
            </app-state-view>

            <div class="flex justify-end">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="applying() !== null" (onClick)="closed.emit()" />
            </div>
        </div>
    </p-dialog>`
})
export class DiscountDialog {
    private readonly api = inject(DiscountsApi);
    private readonly store = inject(SaleStore);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    readonly closed = output<void>();

    protected readonly discounts = rxResource({ stream: () => this.api.all() });

    protected readonly options = computed(() => {
        const applied = new Set(this.store.sale()?.discounts.map((discount) => discount.discountId));
        const discounts = this.discounts.hasValue() ? this.discounts.value() : [];

        return discounts
            .filter((discount) => discount.isActive && !applied.has(discount.id))
            .map((discount) => ({
                discount,
                value: discount.discountType === 'PERCENTAGE' ? `${formatQuantity(discount.value, 2)} %` : formatMoney(discount.value, this.settings.currency()),
                validity: [discount.startDate && `Desde ${formatLocalDate(discount.startDate)}`, discount.endDate && `Hasta ${formatLocalDate(discount.endDate)}`].filter(Boolean).join(' · ')
            }));
    });

    /** El descuento que se está aplicando (RU-G-04). */
    protected readonly applying = signal<number | null>(null);
    protected readonly failure = signal<string | null>(null);

    protected apply(discount: Discount): void {
        if (this.applying() !== null) {
            return;
        }

        this.applying.set(discount.id);
        this.failure.set(null);

        this.store.applyDiscount(discount.id).subscribe({
            next: () => this.closed.emit(),
            error: (error: ApiError) => {
                this.applying.set(null);

                if (handleSaveFailure(error, new FormGroup({}), this.notifier, (message) => this.failure.set(message))) {
                    this.closed.emit();
                } else if (error.code === 'sales.discount_inactive' || error.code === 'discounts.not_found') {
                    this.discounts.reload();
                }
            }
        });
    }
}
