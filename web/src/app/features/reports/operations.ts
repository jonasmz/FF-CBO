import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { DateTimePipe, MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { IconWidget } from '@/app/shared/widgets/icon-widget';
import { StateView } from '@/app/shared/state-view/state-view';
import { AppSettings } from '@/app/core/settings/app-settings';
import { formatMoney } from '@/app/shared/format/format';
import { ReportFilterState } from './report-filter-state';
import { ReportFilters } from './report-filters';
import { ReportsApi } from './reports-api';

/** Caja (sesiones cerradas en el período y diferencias) y compras (proveedores, gasto y margen). Solo ADMIN. */
@Component({
    selector: 'app-operations',
    imports: [RouterLink, MoneyPipe, QuantityPipe, DateTimePipe, IconWidget, StateView, ReportFilters],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Caja y compras</h1>
            <a routerLink=".." queryParamsHandling="preserve" class="underline">Volver al resumen</a>
        </div>

        <app-report-filters />

        @if (state.range()) {
            <h2 class="text-xl! mb-2!">Caja</h2>
            <app-state-view [loading]="cash.isLoading()" [error]="cash.error()" (retry)="cash.reload()">
                @if (cash.hasValue()) {
                    @let c = cash.value();
                    <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 mb-4">
                        <app-icon-widget icon="pi pi-lock" color="primary" label="Sesiones cerradas" [value]="'' + c.sessionCount" help="Por fecha de cierre." />
                        <app-icon-widget icon="pi pi-arrow-down" color="danger" label="Faltante" [value]="money(c.shortageAmount)" help="Suma de las sesiones con contado menor al esperado." />
                        <app-icon-widget icon="pi pi-arrow-up" color="warning" label="Sobrante" [value]="money(c.surplusAmount)" help="Suma de las sesiones con contado mayor al esperado." />
                        <app-icon-widget icon="pi pi-equals" color="info" label="Diferencia neta" [value]="money(c.netDifferenceAmount)" help="Sobrante menos faltante." />
                    </div>
                    <div class="overflow-x-auto mb-4">
                        <table class="w-full">
                            <caption class="sr-only">Sesiones de caja cerradas</caption>
                            <thead><tr><th class="text-left">Sesión</th><th class="text-left">Cierre</th><th class="text-left">Cerró</th><th class="text-right">Apertura</th><th class="text-right">Esperado</th><th class="text-right">Contado</th><th class="text-right">Diferencia</th></tr></thead>
                            <tbody>
                                @for (s of c.sessions; track s.id) {
                                    <tr [class]="s.differenceAmount !== 0 ? 'font-semibold' : ''">
                                        <td>#{{ s.id }}</td><td>{{ s.closedAt | dateTime }}</td><td>{{ s.closedByUserName }}</td>
                                        <td class="text-right">{{ s.openingAmount | money }}</td><td class="text-right">{{ s.expectedClosingAmount | money }}</td><td class="text-right">{{ s.countedClosingAmount | money }}</td>
                                        <td class="text-right" [class]="s.differenceAmount < 0 ? 'text-red-600 dark:text-red-400' : s.differenceAmount > 0 ? 'text-amber-600 dark:text-amber-400' : ''">
                                            {{ s.differenceAmount | money }} @if (s.differenceAmount < 0) { <span>(faltante)</span> } @else if (s.differenceAmount > 0) { <span>(sobrante)</span> }
                                        </td>
                                    </tr>
                                } @empty {
                                    <tr><td colspan="7" class="text-muted-color py-2">Sin sesiones cerradas en el período.</td></tr>
                                }
                            </tbody>
                        </table>
                    </div>
                    <h3 class="text-lg! mb-2!">Entradas y salidas manuales</h3>
                    <table class="w-full mb-6">
                        <thead><tr><th class="text-left">Usuario</th><th class="text-right">Entradas</th><th class="text-right">Importe</th><th class="text-right">Salidas</th><th class="text-right">Importe</th></tr></thead>
                        <tbody>
                            @for (m of c.manualMovements; track m.userId) {
                                <tr><td>{{ m.userName }}</td><td class="text-right">{{ m.cashInCount }}</td><td class="text-right">{{ m.cashInAmount | money }}</td><td class="text-right">{{ m.cashOutCount }}</td><td class="text-right">{{ m.cashOutAmount | money }}</td></tr>
                            } @empty {
                                <tr><td colspan="5" class="text-muted-color py-2">Sin movimientos manuales.</td></tr>
                            }
                        </tbody>
                    </table>
                }
            </app-state-view>

            <h2 class="text-xl! mb-2!">Compras</h2>
            <app-state-view [loading]="purchases.isLoading()" [error]="purchases.error()" (retry)="purchases.reload()">
                @if (purchases.hasValue()) {
                    @let p = purchases.value();
                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 mb-4">
                        <app-icon-widget icon="pi pi-inbox" color="primary" label="Órdenes recibidas" [value]="'' + p.orderCount" help="Por fecha de recepción." />
                        <app-icon-widget icon="pi pi-shopping-bag" color="warning" label="Gasto en compras" [value]="money(p.totalAmount)" help="Total de las órdenes recibidas en el período." />
                    </div>
                    <div class="grid grid-cols-1 xl:grid-cols-2 gap-6">
                        <section>
                            <h3 class="text-lg! mb-2!">Por proveedor</h3>
                            <table class="w-full">
                                <thead><tr><th class="text-left">Proveedor</th><th class="text-right">Órdenes</th><th class="text-right">Importe</th></tr></thead>
                                <tbody>
                                    @for (s of p.suppliers; track s.supplierId) {
                                        <tr><td>{{ s.name }}</td><td class="text-right">{{ s.orderCount }}</td><td class="text-right">{{ s.amount | money }}</td></tr>
                                    } @empty {
                                        <tr><td colspan="3" class="text-muted-color py-2">Sin compras en el período.</td></tr>
                                    }
                                </tbody>
                            </table>
                        </section>
                        <section>
                            <h3 class="text-lg! mb-2!">Gasto por ingrediente</h3>
                            <table class="w-full">
                                <thead><tr><th class="text-left">Ingrediente</th><th class="text-right">Cantidad</th><th class="text-right">Importe</th></tr></thead>
                                <tbody>
                                    @for (i of p.ingredients; track i.ingredientId) {
                                        <tr><td>{{ i.name }}</td><td class="text-right">{{ i.quantity | quantity }} {{ i.baseUnit }}</td><td class="text-right">{{ i.amount | money }}</td></tr>
                                    } @empty {
                                        <tr><td colspan="3" class="text-muted-color py-2">Sin compras en el período.</td></tr>
                                    }
                                </tbody>
                            </table>
                        </section>
                        <section class="xl:col-span-2">
                            <h3 class="text-lg! mb-1!">Margen teórico por producto</h3>
                            <p class="text-muted-color mt-0 mb-2">Con el costo actual de los ingredientes; no depende del período. Sin receta o con ingredientes sin costo se muestra un guion.</p>
                            <table class="w-full">
                                <thead><tr><th class="text-left">Producto</th><th class="text-right">Precio</th><th class="text-right">Costo</th><th class="text-right">Margen</th><th class="text-right">%</th></tr></thead>
                                <tbody>
                                    @for (m of p.margins; track m.menuItemId) {
                                        <tr>
                                            <td>{{ m.name }}</td><td class="text-right">{{ m.price | money }}</td>
                                            <td class="text-right">{{ m.costAmount === null ? '—' : money(m.costAmount) }}</td>
                                            <td class="text-right">{{ m.marginAmount === null ? '—' : money(m.marginAmount) }}</td>
                                            <td class="text-right">{{ m.marginPercent === null ? '—' : m.marginPercent.toLocaleString('es', { maximumFractionDigits: 1 }) + ' %' }}</td>
                                        </tr>
                                    } @empty {
                                        <tr><td colspan="5" class="text-muted-color py-2">Sin productos.</td></tr>
                                    }
                                </tbody>
                            </table>
                        </section>
                    </div>
                }
            </app-state-view>
        }
    </div>`
})
export class Operations {
    private readonly api = inject(ReportsApi);
    private readonly settings = inject(AppSettings);

    protected readonly state = inject(ReportFilterState);

    protected readonly cash = rxResource({
        params: () => this.state.range() ?? undefined,
        stream: ({ params }) => this.api.cash(params.from, params.to)
    });

    protected readonly purchases = rxResource({
        params: () => this.state.range() ?? undefined,
        stream: ({ params }) => this.api.purchases(params.from, params.to)
    });

    protected money(value: number): string {
        return formatMoney(value, this.settings.currency());
    }
}
