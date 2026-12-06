import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { ReportFilterState } from './report-filter-state';
import { ReportFilters } from './report-filters';
import { BreakdownLine, ReportsApi } from './reports-api';

/** Ventas del período: por hora, día de la semana, tipo, categoría, empleado, medio de pago y productos. Solo ADMIN. */
@Component({
    selector: 'app-sales-section',
    imports: [RouterLink, MoneyPipe, QuantityPipe, ReportFilters, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Ventas</h1>
            <a routerLink=".." queryParamsHandling="preserve" class="underline">Volver al resumen</a>
        </div>

        <app-report-filters />

        @if (state.range()) {
            <app-state-view [loading]="report.isLoading()" [error]="report.error()" (retry)="report.reload()">
                @if (report.hasValue()) {
                    @let b = report.value().breakdowns;
                    <p class="text-muted-color mb-4">Venta neta por fecha de completado. Cada desglose suma la venta neta del período, salvo categorías y productos, que van antes de descuentos y cortesías.</p>
                    <div class="grid grid-cols-1 xl:grid-cols-2 gap-6">
                        @for (table of tables(b); track table.title) {
                            <section>
                                <h2 class="text-xl! mb-2!">{{ table.title }}</h2>
                                <table class="w-full">
                                    <caption class="sr-only">{{ table.title }}</caption>
                                    <thead><tr><th class="text-left">{{ table.head }}</th><th class="text-right">Ventas</th><th class="text-right">Venta neta</th></tr></thead>
                                    <tbody>
                                        @for (row of table.rows; track row.key) {
                                            <tr><td>{{ row.label }}</td><td class="text-right">{{ row.salesCount }}</td><td class="text-right">{{ row.netAmount | money }}</td></tr>
                                        } @empty {
                                            <tr><td colspan="3" class="text-muted-color py-2">Sin ventas en el período.</td></tr>
                                        }
                                    </tbody>
                                </table>
                            </section>
                        }
                        <section>
                            <h2 class="text-xl! mb-2!">Por categoría</h2>
                            <table class="w-full">
                                <caption class="sr-only">Ventas por categoría</caption>
                                <thead><tr><th class="text-left">Categoría</th><th class="text-right">Cantidad</th><th class="text-right">Importe</th></tr></thead>
                                <tbody>
                                    @for (row of b.byCategory; track row.categoryId) {
                                        <tr><td>{{ row.name }}</td><td class="text-right">{{ row.quantity | quantity }}</td><td class="text-right">{{ row.amount | money }}</td></tr>
                                    } @empty {
                                        <tr><td colspan="3" class="text-muted-color py-2">Sin ventas en el período.</td></tr>
                                    }
                                </tbody>
                            </table>
                        </section>
                        <section>
                            <h2 class="text-xl! mb-2!">Productos más vendidos</h2>
                            <table class="w-full">
                                <caption class="sr-only">Productos más vendidos</caption>
                                <thead><tr><th class="text-left">Producto</th><th class="text-right">Cantidad</th><th class="text-right">Importe</th></tr></thead>
                                <tbody>
                                    @for (row of report.value().topProducts; track row.menuItemId) {
                                        <tr><td>{{ row.name }}</td><td class="text-right">{{ row.quantity | quantity }}</td><td class="text-right">{{ row.amount | money }}</td></tr>
                                    } @empty {
                                        <tr><td colspan="3" class="text-muted-color py-2">Sin ventas en el período.</td></tr>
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
export class SalesSection {
    private readonly api = inject(ReportsApi);

    protected readonly state = inject(ReportFilterState);

    protected readonly report = rxResource({
        params: () => this.state.range() ?? undefined,
        stream: ({ params }) => this.api.sales(params.from, params.to)
    });

    protected tables(b: { byHour: BreakdownLine[]; byWeekday: BreakdownLine[]; bySaleType: BreakdownLine[]; byEmployee: BreakdownLine[]; byPaymentMethod: BreakdownLine[] }) {
        return [
            { title: 'Por hora', head: 'Hora', rows: b.byHour },
            { title: 'Por día de la semana', head: 'Día', rows: b.byWeekday },
            { title: 'Por tipo de venta', head: 'Tipo', rows: b.bySaleType },
            { title: 'Por empleado', head: 'Empleado', rows: b.byEmployee },
            { title: 'Por medio de pago', head: 'Medio', rows: b.byPaymentMethod }
        ];
    }
}
