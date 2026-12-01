import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { PageRequest } from '@/app/core/api/page';
import { LocalDatePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateView } from '@/app/shared/state-view/state-view';
import { SuppliersApi } from '../suppliers/suppliers-api';
import { PURCHASE_ORDER_STATUSES, orderName } from './order-status';
import { PurchaseOrderSummary, PurchaseOrdersApi } from './purchase-orders-api';

/** Órdenes de compra de todos los estados; las acciones de cada una están en su pantalla. */
@Component({
    selector: 'app-purchase-orders',
    imports: [RouterLink, ButtonModule, TagModule, LocalDatePipe, MoneyPipe, PagedTable, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Órdenes de compra</h1>
            <p-button [attr.tabindex]="-1" label="Nueva orden" icon="pi pi-plus" styleClass="min-h-[44px]" routerLink="new" />
        </div>

        <app-state-view [loading]="!suppliers.hasValue()" [error]="suppliers.error()" (retry)="suppliers.reload()">
            <app-paged-table [source]="source" emptyMessage="No hay órdenes de compra.">
                <ng-template #columns>
                    <tr>
                        <th>Orden</th>
                        <th>Fecha</th>
                        <th>Proveedor</th>
                        <th>Estado</th>
                        <th class="text-right!">Total</th>
                        <th class="text-right!">Detalle</th>
                    </tr>
                </ng-template>
                <ng-template #row let-order>
                    <tr>
                        <td class="break-all">{{ name(order) }}</td>
                        <td>{{ order.orderDate | localDate }}</td>
                        <td class="break-words">{{ supplierName(order.supplierId) }}</td>
                        <td>
                            <p-tag [value]="status(order).label" [severity]="status(order).severity" />
                        </td>
                        <td class="text-right! whitespace-nowrap">{{ order.totalAmount | money }}</td>
                        <td>
                            <div class="flex justify-end">
                                <p-button
                                    [attr.tabindex]="-1"
                                    [icon]="order.status === 'DRAFT' ? 'pi pi-pencil' : 'pi pi-eye'"
                                    [text]="true"
                                    [rounded]="true"
                                    styleClass="min-h-[44px] min-w-[44px]"
                                    [ariaLabel]="(order.status === 'DRAFT' ? 'Editar ' : 'Ver ') + name(order)"
                                    [title]="order.status === 'DRAFT' ? 'Editar' : 'Ver detalle'"
                                    [routerLink]="[order.id]"
                                />
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </app-state-view>
    </div>`
})
export class PurchaseOrders {
    private readonly orders = inject(PurchaseOrdersApi);
    private readonly suppliersApi = inject(SuppliersApi);

    protected readonly suppliers = rxResource({ stream: () => this.suppliersApi.all() });

    protected readonly source = (request: PageRequest) => this.orders.list(request);

    protected readonly name = orderName;

    protected status(order: PurchaseOrderSummary) {
        return PURCHASE_ORDER_STATUSES[order.status];
    }

    protected supplierName(id: number): string {
        return (this.suppliers.hasValue() ? this.suppliers.value().find((supplier) => supplier.id === id)?.name : undefined) ?? '—';
    }
}
