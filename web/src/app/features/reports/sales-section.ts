import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { TableModule } from '@openng/optimus-ui/table';
import { ButtonModule } from '@openng/optimus-ui/button';
import { RouterLink } from '@angular/router';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { formatLocalDate, formatMoney } from '@/app/shared/format/format';
import { MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { Chart } from '@/app/shared/chart/chart';
import { StateView } from '@/app/shared/state-view/state-view';
import { ReportFilterState } from './report-filter-state';
import { ReportFilters } from './report-filters';
import { isPartialDay, rangeFileName, rangeLabel } from './report-range';
import { BreakdownLine, ReportsApi } from './reports-api';

/** Ventas del período: por hora, día de la semana, tipo, categoría, empleado, medio de pago y productos. Solo ADMIN. */
@Component({
    selector: 'app-sales-section',
    imports: [TableModule, ButtonModule, RouterLink, MoneyPipe, QuantityPipe, ReportFilters, StateView, Chart],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Ventas</h1>
            <a routerLink=".." queryParamsHandling="preserve" class="underline">Volver al resumen</a>
        </div>

        <app-report-filters>
            <p-button label="Resumen en Excel" icon="pi pi-file-excel" styleClass="min-h-[44px]" [disabled]="!state.range() || !!downloading()" [loading]="downloading() === 'xlsx'" (onClick)="download('xlsx')" />
            <p-button label="Resumen en PDF" icon="pi pi-file-pdf" severity="secondary" styleClass="min-h-[44px]" [disabled]="!state.range() || !!downloading()" [loading]="downloading() === 'pdf'" (onClick)="download('pdf')" />
        </app-report-filters>

        @if (state.range()) {
            <app-state-view [loading]="report.isLoading()" [error]="report.error()" (retry)="report.reload()">
                @if (report.hasValue()) {
                    @let b = report.value().breakdowns;
                    <p class="font-medium mb-2">Período: {{ period() }}</p>
                    <p class="text-muted-color mb-4">Venta neta por fecha de completado. Cada desglose suma la venta neta del período, salvo categorías y productos, que van antes de descuentos y cortesías.</p>
                    <div class="grid grid-cols-1 xl:grid-cols-2 gap-6 mb-6">
                        <app-chart title="Ventas por día" type="line" categoryLabel="Fecha" [labels]="dayLabels()" [series]="[{ label: 'Total vendido', data: dayValues() }]" [format]="fmt" />
                        <app-chart title="Venta neta por hora" categoryLabel="Hora" [labels]="labelsOf(b.byHour)" [series]="[{ label: 'Venta neta', data: netOf(b.byHour) }]" [format]="fmt" />
                        <app-chart title="Venta neta por día de la semana" categoryLabel="Día" [labels]="labelsOf(b.byWeekday)" [series]="[{ label: 'Venta neta', data: netOf(b.byWeekday) }]" [format]="fmt" />
                        <app-chart title="Venta neta por tipo de venta" type="doughnut" categoryLabel="Tipo" [labels]="labelsOf(b.bySaleType)" [series]="[{ label: 'Venta neta', data: netOf(b.bySaleType) }]" [format]="fmt" />
                        <app-chart title="Importe por categoría" type="horizontalBar" categoryLabel="Categoría" [labels]="categoryLabels()" [series]="[{ label: 'Importe', data: categoryValues() }]" [format]="fmt" />
                    </div>
                    <div class="grid grid-cols-1 xl:grid-cols-2 gap-6">
                        @for (table of tables(b); track table.title) {
                            <section>
                                <h2 class="text-xl! mb-2!">{{ table.title }}</h2>
                                <p-table [value]="table.rows">
<ng-template #header><tr><th>{{ table.head }}</th><th class="text-right!">Ventas</th><th class="text-right!">Venta neta</th></tr></ng-template>
<ng-template #body let-row><tr><td>{{ row.label }}</td><td class="text-right!">{{ row.salesCount }}</td><td class="text-right!">{{ row.netAmount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="3" class="text-center! text-muted-color">Sin ventas en el período.</td></tr></ng-template>
</p-table>
                            </section>
                        }
                        <section>
                            <h2 class="text-xl! mb-2!">Por categoría</h2>
                            <p-table [value]="b.byCategory">
<ng-template #header><tr><th>Categoría</th><th class="text-right!">Cantidad</th><th class="text-right!">Importe</th></tr></ng-template>
<ng-template #body let-row><tr><td>{{ row.name }}</td><td class="text-right!">{{ row.quantity | quantity }}</td><td class="text-right!">{{ row.amount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="3" class="text-center! text-muted-color">Sin ventas en el período.</td></tr></ng-template>
</p-table>
                        </section>
                        <section>
                            <h2 class="text-xl! mb-2!">Productos más vendidos</h2>
                            <p-table [value]="report.value().topProducts">
<ng-template #header><tr><th>Producto</th><th class="text-right!">Cantidad</th><th class="text-right!">Importe</th></tr></ng-template>
<ng-template #body let-row><tr><td>{{ row.name }}</td><td class="text-right!">{{ row.quantity | quantity }}</td><td class="text-right!">{{ row.amount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="3" class="text-center! text-muted-color">Sin ventas en el período.</td></tr></ng-template>
</p-table>
                        </section>
                    </div>
                }
            </app-state-view>
        }
    </div>`
})
export class SalesSection {
    private readonly api = inject(ReportsApi);
    private readonly settings = inject(AppSettings);
    private readonly notifier = inject(Notifier);

    protected readonly state = inject(ReportFilterState);

    protected readonly report = rxResource({
        params: () => this.state.range() ?? undefined,
        stream: ({ params }) => this.api.sales(params)
    });

    protected readonly downloading = signal<'xlsx' | 'pdf' | null>(null);

    protected readonly fmt = (value: number) => formatMoney(value, this.settings.currency());
    protected readonly period = computed(() => {
        const range = this.state.range();

        return range ? rangeLabel(range) : '';
    });

    /** Un día de un extremo con hora cubre solo parte del día (RN-11-29). */
    private dayLabel(date: string): string {
        const range = this.state.range();

        return formatLocalDate(date) + (range && isPartialDay(date, range) ? ' (parcial)' : '');
    }

    protected readonly dayLabels = computed(() => (this.report.hasValue() ? this.report.value().dailySales.map((d) => this.dayLabel(d.date)) : []));
    protected readonly dayValues = computed(() => (this.report.hasValue() ? this.report.value().dailySales.map((d) => d.totalAmount) : []));
    protected readonly categoryLabels = computed(() => (this.report.hasValue() ? this.report.value().breakdowns.byCategory.map((c) => c.name) : []));
    protected readonly categoryValues = computed(() => (this.report.hasValue() ? this.report.value().breakdowns.byCategory.map((c) => c.amount) : []));

    protected labelsOf(lines: BreakdownLine[]): string[] {
        return lines.map((l) => l.label);
    }

    protected netOf(lines: BreakdownLine[]): number[] {
        return lines.map((l) => l.netAmount);
    }

    protected tables(b: { byHour: BreakdownLine[]; byWeekday: BreakdownLine[]; bySaleType: BreakdownLine[]; byEmployee: BreakdownLine[]; byPaymentMethod: BreakdownLine[] }) {
        return [
            { title: 'Por hora', head: 'Hora', rows: b.byHour },
            { title: 'Por día de la semana', head: 'Día', rows: b.byWeekday },
            { title: 'Por tipo de venta', head: 'Tipo', rows: b.bySaleType },
            { title: 'Por empleado', head: 'Empleado', rows: b.byEmployee },
            { title: 'Por medio de pago', head: 'Medio', rows: b.byPaymentMethod }
        ];
    }

    /** Resumen de ventas del período: totales, cobros, anulaciones y deuda, detalle de ventas con productos y cobros, y productos vendidos. */
    protected download(format: 'xlsx' | 'pdf'): void {
        const range = this.state.range();

        if (!range) {
            return;
        }

        this.downloading.set(format);
        this.api.exportSalesSummary(range, format).subscribe({
            next: (blob) => {
                const link = document.createElement('a');

                link.href = URL.createObjectURL(blob);
                link.download = `resumen-ventas-${rangeFileName(range)}.${format}`;
                link.click();
                URL.revokeObjectURL(link.href);
                this.downloading.set(null);
            },
            error: (error: ApiError) => {
                this.downloading.set(null);

                if (error.code === 'reports.too_large') {
                    this.notifier.warn('El informe es demasiado grande', 'Supera el máximo de 20 000 ventas. Acote el rango de fechas.');
                } else {
                    this.notifier.error('No se pudo descargar el resumen', error.message);
                }
            }
        });
    }
}
