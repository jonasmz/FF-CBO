import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { Sale, SaleItem } from '../sales-api';
import { SaleStore } from './sale-store';

/** Líneas y descuentos de la venta, con los importes de la API (RU-G-02). */
@Component({
    selector: 'app-sale-account',
    imports: [ButtonModule, MoneyPipe, QuantityPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<h2 class="text-xl! mt-0!">Cuenta</h2>

        @if (sale().items.length === 0) {
            <p class="text-center text-muted-color py-4">Todavía no hay productos.</p>
        } @else {
            <ul class="list-none p-0 m-0">
                @for (item of sale().items; track item.id) {
                    <li class="flex flex-wrap items-center justify-between gap-x-2 gap-y-2 py-3 border-b border-surface">
                        <div class="min-w-0 flex-1 basis-20">
                            <div class="font-medium break-words">{{ item.itemName }}</div>
                            <div class="text-muted-color">{{ item.quantity | quantity }} × {{ item.unitPrice | money }}</div>
                            @if (item.notes) {
                                <div class="italic break-words whitespace-pre-line">{{ item.notes }}</div>
                            }
                        </div>
                        <div class="flex items-center gap-1 ml-auto">
                            <span class="font-medium whitespace-nowrap mr-2">{{ item.lineTotalAmount | money }}</span>
                            @if (editable()) {
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" styleClass="min-h-[44px] min-w-[44px]" [ariaLabel]="'Editar ' + item.itemName" [disabled]="store.busy()" (onClick)="edit.emit(item)" />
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
                            }
                        </div>
                    </li>
                }
            </ul>
        }

        <dl class="m-0 mt-4 flex flex-col gap-2">
            <div class="flex justify-between gap-4">
                <dt>Subtotal</dt>
                <dd class="m-0 whitespace-nowrap">{{ sale().subtotalAmount | money }}</dd>
            </div>
            @for (discount of sale().discounts; track discount.discountId) {
                <div class="flex justify-between gap-4">
                    <dt class="break-words">{{ discount.name }}</dt>
                    <dd class="m-0 whitespace-nowrap">−{{ discount.appliedAmount | money }}</dd>
                </div>
            }
        </dl>`
})
export class SaleAccount {
    protected readonly store = inject(SaleStore);

    readonly sale = input.required<Sale>();

    readonly editable = input(false);

    readonly edit = output<SaleItem>();

    readonly remove = output<SaleItem>();
}
