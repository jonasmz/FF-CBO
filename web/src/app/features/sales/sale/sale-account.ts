import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { PaymentMethod } from '@/app/features/catalog/payment-methods/payment-methods-api';
import { correctedQuantities } from '@/app/features/reversals/corrected-quantities';
import { formatQuantity } from '@/app/shared/format/format';
import { DateTimePipe, MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { sumAmounts } from '@/app/shared/money/money';
import { Sale, SaleCombo, SaleDiscount, SaleItem } from '../sales-api';
import { netTotal } from './net-total';
import { SaleStore } from './sale-store';

/** Líneas, descuentos y cobros de la venta, con los importes de la API (RU-G-02). */
@Component({
    selector: 'app-sale-account',
    imports: [NgTemplateOutlet, ButtonModule, DateTimePipe, MoneyPipe, QuantityPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<h2 class="text-xl! mt-0!">Cuenta</h2>

        @if (sale().items.length === 0) {
            <p class="text-center text-muted-color py-4">Todavía no hay productos.</p>
        } @else {
            <ul class="list-none p-0 m-0">
                @for (combo of sale().combos; track combo.saleComboId) {
                    @let locked = hasAdjustments(combo.saleComboId);
                    <li class="my-3 p-3 rounded-xl border-2 border-primary">
                        <div class="flex flex-wrap items-center justify-between gap-2">
                            <div class="font-semibold break-words min-w-0">{{ combo.quantity | quantity }} × {{ combo.name }}</div>
                            <span class="font-semibold whitespace-nowrap ml-auto">{{ combo.totalAmount | money }}</span>
                        </div>
                        <ul class="list-none p-0 m-0 pl-3">
                            @for (item of linesOf(combo.saleComboId); track item.id) {
                                <ng-container [ngTemplateOutlet]="lineRow" [ngTemplateOutletContext]="{ $implicit: item }" />
                            }
                        </ul>
                        <div class="flex justify-between gap-4 mt-2">
                            <span>Descuento del combo</span>
                            <span class="whitespace-nowrap">−{{ combo.discountAmount | money }}</span>
                        </div>
                        @if (editable()) {
                            @if (locked) {
                                <p class="text-muted-color mt-2 mb-0">Tiene anulaciones o cortesías: no se puede cambiar ni quitar.</p>
                            } @else {
                                @let pending = store.isPending('saleCombo:' + combo.saleComboId);
                                <div class="flex items-center justify-end gap-2 mt-2">
                                    <p-button
                                        icon="pi pi-minus"
                                        [outlined]="true"
                                        styleClass="min-h-[44px] min-w-[44px]"
                                        [ariaLabel]="'Quitar uno de ' + combo.name"
                                        [disabled]="store.busy() || combo.quantity <= 1"
                                        (onClick)="changeCombo.emit({ combo, quantity: combo.quantity - 1 })"
                                    />
                                    <p-button
                                        icon="pi pi-plus"
                                        [outlined]="true"
                                        styleClass="min-h-[44px] min-w-[44px]"
                                        [ariaLabel]="'Sumar uno de ' + combo.name"
                                        [disabled]="store.busy()"
                                        (onClick)="changeCombo.emit({ combo, quantity: combo.quantity + 1 })"
                                    />
                                    <p-button
                                        icon="pi pi-trash"
                                        severity="danger"
                                        [text]="true"
                                        [rounded]="true"
                                        styleClass="min-h-[44px] min-w-[44px]"
                                        [ariaLabel]="'Quitar combo ' + combo.name"
                                        [loading]="pending"
                                        [disabled]="store.busy()"
                                        (onClick)="removeCombo.emit(combo)"
                                    />
                                </div>
                            }
                        }
                    </li>
                }
                @for (item of linesOf(null); track item.id) {
                    <ng-container [ngTemplateOutlet]="lineRow" [ngTemplateOutletContext]="{ $implicit: item }" />
                }
            </ul>
        }

        <ng-template #lineRow let-item>
                    <li class="flex flex-wrap items-center justify-between gap-x-2 gap-y-2 py-3 border-b border-surface">
                        <div class="min-w-0 flex-1 basis-20">
                            <div class="font-medium break-words">{{ item.itemName }}</div>
                            <div class="text-muted-color">{{ item.quantity | quantity }} × {{ item.unitPrice | money }}</div>
                            @if (adjusted().notes.get(item.id); as note) {
                                <div class="font-medium">{{ note }}</div>
                            }
                            @if (item.notes) {
                                <div class="italic break-words whitespace-pre-line">{{ item.notes }}</div>
                            }
                        </div>
                        <div class="flex items-center gap-1 ml-auto">
                            <span class="font-medium whitespace-nowrap mr-2">{{ item.lineTotalAmount | money }}</span>
                            @if (editable() && item.saleComboId === null) {
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" styleClass="min-h-[44px] min-w-[44px]" [ariaLabel]="'Editar ' + item.itemName" [disabled]="store.busy()" (onClick)="edit.emit(item)" />
                                @if (!adjusted().lines.has(item.id)) {
                                    <p-button
                                        icon="pi pi-trash"
                                        severity="danger"
                                        [text]="true"
                                        [rounded]="true"
                                        styleClass="min-h-[44px] min-w-[44px]"
                                        [ariaLabel]="'Quitar ' + item.itemName"
                                        [loading]="store.isPending('item:' + item.id)"
                                        [disabled]="store.isPending('item:' + item.id)"
                                        (onClick)="remove.emit(item)"
                                    />
                                } @else {
                                    <!-- Conserva la alineación de los importes. -->
                                    <span class="min-w-[44px]" aria-hidden="true"></span>
                                }
                            }
                        </div>
                    </li>
        </ng-template>

        <dl class="m-0 mt-4 flex flex-col gap-2">
            <div class="flex justify-between gap-4">
                <dt>Subtotal</dt>
                <dd class="m-0 whitespace-nowrap">{{ sale().subtotalAmount | money }}</dd>
            </div>
            @if (sale().combos.length > 0) {
                <div class="flex justify-between gap-4">
                    <dt>Descuentos de combos</dt>
                    <dd class="m-0 whitespace-nowrap">−{{ sale().discountAmount | money }}</dd>
                </div>
            }
            @for (discount of sale().discounts; track discount.discountId) {
                <div class="flex items-center justify-between gap-4">
                    <dt class="break-words">{{ discount.name }}</dt>
                    <dd class="m-0 flex items-center gap-1 whitespace-nowrap">
                        −{{ discount.appliedAmount | money }}
                        @if (editable()) {
                            <p-button
                                icon="pi pi-trash"
                                severity="danger"
                                [text]="true"
                                [rounded]="true"
                                styleClass="min-h-[44px] min-w-[44px]"
                                [ariaLabel]="'Quitar descuento ' + discount.name"
                                [loading]="store.isPending('discount:' + discount.discountId)"
                                [disabled]="store.busy()"
                                (onClick)="removeDiscount.emit(discount)"
                            />
                        }
                    </dd>
                </div>
            }
            @if (totals(); as totals) {
                <div class="flex justify-between gap-4 pt-2 border-t border-surface">
                    <dt>Total</dt>
                    <dd class="m-0 whitespace-nowrap">{{ sale().totalAmount | money }}</dd>
                </div>
                @for (correction of totals.corrections; track correction.label) {
                    <div class="flex justify-between gap-4">
                        <dt>{{ correction.label }}</dt>
                        <dd class="m-0 whitespace-nowrap">−{{ correction.amount | money }}</dd>
                    </div>
                }
                <div class="flex justify-between gap-4 text-lg font-semibold">
                    <dt>Total neto</dt>
                    <dd class="m-0 whitespace-nowrap">{{ totals.net | money }}</dd>
                </div>
            }
        </dl>

        @if (editable()) {
            <p-button label="Agregar descuento" icon="pi pi-percentage" [outlined]="true" styleClass="w-full min-h-[44px]" class="block mt-4" [disabled]="store.busy() || sale().combos.length > 0" (onClick)="addDiscount.emit()" />
            @if (sale().combos.length > 0) {
                <small class="block mt-2 text-muted-color">Los descuentos no se combinan con combos.</small>
            }
        }

        @if (sale().payments.length > 0) {
            <h3 class="text-lg! mt-6! mb-2!">Cobros</h3>
            <ul class="list-none p-0 m-0">
                @for (payment of sale().payments; track payment.id) {
                    <li class="flex justify-between gap-4 py-2 border-b border-surface">
                        <div class="min-w-0">
                            <div class="font-medium break-words">{{ methodName(payment.paymentMethodId) }}</div>
                            <div class="text-muted-color break-words">
                                {{ payment.paidAt | dateTime }}
                                @if (payment.reference) {
                                    · {{ payment.reference }}
                                }
                            </div>
                        </div>
                        <span class="font-medium whitespace-nowrap">{{ payment.amount | money }}</span>
                    </li>
                }
            </ul>
        }`
})
export class SaleAccount {
    protected readonly store = inject(SaleStore);

    readonly sale = input.required<Sale>();

    readonly editable = input(false);

    /** Para nombrar el medio de cada cobro. */
    readonly paymentMethods = input.required<PaymentMethod[]>();

    readonly edit = output<SaleItem>();

    readonly remove = output<SaleItem>();

    readonly changeCombo = output<{ combo: SaleCombo; quantity: number }>();

    readonly removeCombo = output<SaleCombo>();

    readonly addDiscount = output<void>();

    readonly removeDiscount = output<SaleDiscount>();

    /**
     * `lines`: las que tienen ajustes, en cualquier estado, y no se quitan (RU-06-10). `notes`: lo ya anulado,
     * bonificado y reintegrado de cada una, según lo confirmado (RU-06-05).
     */
    protected readonly adjusted = computed(() => {
        const lines = new Set(this.store.adjustments().map((adjustment) => adjustment.saleItemId));
        const notes = new Map(
            [...correctedQuantities(this.store.adjustments(), this.store.refunds())].map(([id, { voided, courtesy, refunded }]) => {
                const parts = [
                    ['Anulado', voided],
                    ['Bonificado', courtesy],
                    ['Reintegrado', refunded]
                ] as const;

                return [
                    id,
                    parts
                        .filter(([, units]) => units > 0)
                        .map(([label, units]) => `${label}: ${formatQuantity(units / 1000)}`)
                        .join(' · ')
                ];
            })
        );

        return { lines, notes };
    });

    /** El total neto y lo que restan las anulaciones y las cortesías confirmadas (RU-06-12). */
    protected readonly totals = computed(() => {
        const totals = netTotal(this.sale());

        if (!totals) {
            return null;
        }

        const confirmed = this.store.adjustments().filter((adjustment) => adjustment.status === 'CONFIRMED');
        const corrections = (
            [
                ['Anulaciones', 'PRODUCT_VOID'],
                ['Cortesías', 'COURTESY']
            ] as const
        )
            .map(([label, type]) => ({ label, amount: sumAmounts(confirmed.filter((adjustment) => adjustment.adjustmentType === type).map((adjustment) => adjustment.amount)) }))
            .filter((correction) => correction.amount > 0);

        return { net: totals.net, corrections };
    });

    protected linesOf(saleComboId: number | null): SaleItem[] {
        return this.sale().items.filter((item) => item.saleComboId === saleComboId);
    }

    protected hasAdjustments(saleComboId: number): boolean {
        return this.linesOf(saleComboId).some((item) => this.adjusted().lines.has(item.id));
    }

    protected methodName(id: number): string {
        return this.paymentMethods().find((method) => method.id === id)?.name ?? `Medio #${id}`;
    }
}
