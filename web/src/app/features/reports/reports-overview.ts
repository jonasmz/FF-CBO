import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { TableModule } from '@openng/optimus-ui/table';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Chart } from '@/app/shared/chart/chart';
import { formatLocalDate, formatMoney, formatQuantity } from '@/app/shared/format/format';
import { MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { IconWidget } from '@/app/shared/widgets/icon-widget';
import { ProgressWidget } from '@/app/shared/widgets/progress-widget';
import { StatWidget } from '@/app/shared/widgets/stat-widget';
import { ReportFilterState } from './report-filter-state';
import { ReportFilters } from './report-filters';
import { isPartialDay, rangeFileName, rangeLabel } from './report-range';
import { ReportsApi, SalesComparison, SalesIndicator, SalesReport } from './reports-api';

const SECTIONS = [
    { path: 'sales', label: 'Ventas', icon: 'pi pi-shopping-cart' },
    { path: 'collections', label: 'Cobros y deudas', icon: 'pi pi-wallet' },
    { path: 'sales-payments', label: 'Ventas y cobros', icon: 'pi pi-list' },
    { path: 'operations', label: 'Caja y compras', icon: 'pi pi-briefcase' }
];

/** Panel de reportes: widgets con indicadores y tendencia, gráficos y tablas del período. Solo ADMIN. */
@Component({
    selector: 'app-reports-overview',
    imports: [TableModule, RouterLink, ButtonModule, MessageModule, MoneyPipe, QuantityPipe, ReportFilters, StateView, StatWidget, IconWidget, ProgressWidget, Chart],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="flex flex-col gap-6">
        <div class="card mb-0!">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Panel de reportes</h1>
                <nav aria-label="Secciones de reportes" class="flex flex-wrap gap-2">
                    @for (section of sections; track section.path) {
                        <a [routerLink]="section.path" queryParamsHandling="preserve" class="inline-flex items-center gap-2 min-h-[44px] px-4 rounded-border border border-surface hover:bg-emphasis no-underline">
                            <i [class]="section.icon" aria-hidden="true"></i>{{ section.label }}
                        </a>
                    }
                </nav>
            </div>
            <app-report-filters class="block mb-0!">
                <p-button label="Informe en Excel" icon="pi pi-file-excel" styleClass="min-h-[44px]" [disabled]="!state.range() || !!downloading()" [loading]="downloading() === 'xlsx'" (onClick)="download('xlsx')" />
                <p-button label="Informe en PDF" icon="pi pi-file-pdf" severity="secondary" styleClass="min-h-[44px]" [disabled]="!state.range() || !!downloading()" [loading]="downloading() === 'pdf'" (onClick)="download('pdf')" />
            </app-report-filters>
        </div>

        @if (state.range()) {
            <app-state-view [loading]="report.isLoading() || collections.isLoading()" [error]="report.error() ?? collections.error()" (retry)="reload()">
                @if (report.hasValue() && collections.hasValue()) {
                    @let data = report.value();
                    @let cobros = collections.value();
                    @let debt = cobros.debt;
                    <div class="flex flex-col gap-6">
                    <p class="font-medium m-0">Período: {{ period() }}</p>
                    @if (data.comparison; as comparison) {
                        <p class="text-muted-color m-0">Comparado con {{ previousPeriod(comparison) }}.</p>
                    }

                    @if (debt.openCount > 0) {
                        <p-message severity="warn">
                            Hay {{ debt.openCount }} {{ debt.openCount === 1 ? 'venta con deuda' : 'ventas con deuda' }} por {{ debt.openAmount | money }}.
                            <a routerLink="/sales" [queryParams]="{ status: 'DEBT' }" class="underline ml-2">Ver ventas con deuda</a>
                        </p-message>
                    }

                    <section aria-label="Indicadores principales" class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
                        <app-stat-widget label="Venta neta" icon="pi pi-dollar" color="primary" [value]="money(data.totals.netSalesAmount)" help="Por fecha de completado, sin anulaciones ni cortesías." [series]="netByDay()" [trend]="!!ind('netSalesAmount')" [deltaPercent]="ind('netSalesAmount')?.deltaPercent ?? null" [previous]="prev('netSalesAmount', true)" />
                        <app-stat-widget label="Ventas completadas" icon="pi pi-shopping-cart" color="info" [value]="qty(data.totals.salesCount)" help="Por fecha de completado." [series]="countByDay()" [trend]="!!ind('salesCount')" [deltaPercent]="ind('salesCount')?.deltaPercent ?? null" [previous]="prev('salesCount', false)" />
                        <app-stat-widget label="Cobrado neto" icon="pi pi-wallet" color="success" [value]="money(cobros.collected.netAmount)" help="Por fecha de cobro, menos devoluciones." [series]="collectedByDay()" />
                        <app-stat-widget label="Deuda abierta" icon="pi pi-exclamation-triangle" color="danger" [value]="money(debt.openAmount)" [help]="debt.openCount + ' ventas con saldo, a hoy (' + debt.asOf + ').'" />
                    </section>

                    <section aria-label="Otros indicadores" class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
                        <app-icon-widget label="Promedio por venta" icon="pi pi-receipt" color="primary" [value]="money(data.totals.averageTicketAmount)" [trend]="!!ind('averageTicketAmount')" [deltaPercent]="ind('averageTicketAmount')?.deltaPercent ?? null" />
                        <app-icon-widget label="Promedio por día del período" icon="pi pi-calendar" color="info" [value]="averageMoney(data.totals.averageDailyAmount)" [help]="data.totals.averageDailyAmount === null ? 'No aplica con horas.' : 'Entre los ' + data.days + ' días del rango, con o sin ventas.'" [trend]="!!ind('averageDailyAmount')" [deltaPercent]="ind('averageDailyAmount')?.deltaPercent ?? null" />
                        <app-icon-widget label="Promedio por día con ventas" icon="pi pi-calendar-plus" color="info" [value]="averageMoney(data.totals.averageActiveDayAmount)" [help]="(data.totals.averageActiveDayAmount === null ? 'No aplica con horas. ' : '') + 'Solo los ' + data.totals.activeDays + (data.totals.activeDays === 1 ? ' día' : ' días') + ' con ventas.'" [trend]="!!ind('averageActiveDayAmount')" [deltaPercent]="ind('averageActiveDayAmount')?.deltaPercent ?? null" />
                        <app-icon-widget label="Total vendido" icon="pi pi-chart-bar" color="success" [value]="money(data.totals.totalAmount)" help="Antes de anulaciones y cortesías." [trend]="!!ind('totalAmount')" [deltaPercent]="ind('totalAmount')?.deltaPercent ?? null" />
                        <app-icon-widget label="Anulaciones" icon="pi pi-times-circle" color="danger" [value]="money(data.totals.voidAmount)" [help]="data.totals.voidCount + ' confirmadas'" [trend]="!!ind('voidAmount')" [deltaPercent]="ind('voidAmount')?.deltaPercent ?? null" [higherIsBetter]="false" />
                        <app-icon-widget label="Cortesías" icon="pi pi-gift" color="warning" [value]="money(data.totals.courtesyAmount)" [help]="data.totals.courtesyCount + ' confirmadas'" [trend]="!!ind('courtesyAmount')" [deltaPercent]="ind('courtesyAmount')?.deltaPercent ?? null" [higherIsBetter]="false" />
                        <app-icon-widget label="Reintegros" icon="pi pi-replay" color="warning" [value]="money(data.totals.refundAmount)" [help]="data.totals.refundCount + ' confirmados'" [trend]="!!ind('refundAmount')" [deltaPercent]="ind('refundAmount')?.deltaPercent ?? null" [higherIsBetter]="false" />
                    </section>

                    <section class="grid grid-cols-1 xl:grid-cols-3 gap-4">
                        <div class="card mb-0! xl:col-span-2">
                            <app-chart title="Ventas por día" type="bar" categoryLabel="Fecha" [labels]="dayLabels()" [series]="[{ label: 'Total vendido', data: totalByDay() }]" [format]="fmt" />
                        </div>
                        <div class="card mb-0!">
                            <app-chart title="Cobrado por medio de pago" type="doughnut" categoryLabel="Medio" [labels]="methodLabels()" [series]="[{ label: 'Cobrado neto', data: methodValues() }]" [format]="fmt" />
                        </div>
                    </section>

                    <section class="grid grid-cols-1 xl:grid-cols-3 gap-4">
                        <app-progress-widget label="Tasa de cobro" color="success" [value]="rate()" [percent]="ratePercent()" caption="Cobrado de las ventas del período entre su venta neta." />
                        <div class="card mb-0! xl:col-span-2">
                            <h2 class="text-xl! mt-0! mb-3!">Deuda por antigüedad</h2>
                            <p-table [value]="debt.byAge">
                                <ng-template #header><tr><th>Tramo</th><th class="text-right!">Ventas</th><th class="text-right!">Importe</th></tr></ng-template>
                                <ng-template #body let-row><tr><td>{{ row.label }}</td><td class="text-right!">{{ row.count }}</td><td class="text-right!">{{ row.amount | money }}</td></tr></ng-template>
                                <ng-template #emptymessage><tr><td colspan="3" class="text-center! text-muted-color">No hay deuda abierta.</td></tr></ng-template>
                            </p-table>
                        </div>
                    </section>

                    <section class="grid grid-cols-1 xl:grid-cols-2 gap-4">
                        <div class="card mb-0!">
                            <h2 class="text-xl! mt-0! mb-3!">Productos más vendidos</h2>
                            <p-table [value]="data.topProducts.slice(0, 5)">
<ng-template #header><tr><th>#</th><th>Producto</th><th class="text-right!">Cantidad</th><th class="text-right!">Importe</th></tr></ng-template>
<ng-template #body let-product let-i="rowIndex"><tr><td>{{ i + 1 }}</td><td>{{ product.name }}</td><td class="text-right!">{{ product.quantity | quantity }}</td><td class="text-right!">{{ product.amount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="4" class="text-center! text-muted-color">Sin ventas en el período.</td></tr></ng-template>
</p-table>
                            <a routerLink="sales" queryParamsHandling="preserve" class="underline inline-block mt-3">Ver todas las ventas</a>
                        </div>
                        <div class="card mb-0!">
                            <h2 class="text-xl! mt-0! mb-3!">Ventas por tipo</h2>
                            <p-table [value]="data.breakdowns.bySaleType">
<ng-template #header><tr><th>Tipo</th><th class="text-right!">Ventas</th><th class="text-right!">Venta neta</th></tr></ng-template>
<ng-template #body let-row><tr><td>{{ row.label }}</td><td class="text-right!">{{ row.salesCount }}</td><td class="text-right!">{{ row.netAmount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="3" class="text-center! text-muted-color">Sin ventas en el período.</td></tr></ng-template>
</p-table>
                            <a routerLink="collections" queryParamsHandling="preserve" class="underline inline-block mt-3">Ver cobros y deudas</a>
                        </div>
                    </section>
                    </div>
                }
            </app-state-view>
        }
    </div>`
})
export class ReportsOverview {
    private readonly api = inject(ReportsApi);
    private readonly settings = inject(AppSettings);
    private readonly notifier = inject(Notifier);

    protected readonly state = inject(ReportFilterState);
    protected readonly sections = SECTIONS;
    protected readonly downloading = signal<'xlsx' | 'pdf' | null>(null);

    protected readonly report = rxResource({
        params: () => {
            const range = this.state.range();

            return range ? { range, compare: this.state.compare() } : undefined;
        },
        stream: ({ params }) => this.api.sales(params.range, params.compare)
    });

    protected readonly collections = rxResource({
        params: () => this.state.range() ?? undefined,
        stream: ({ params }) => this.api.collections(params)
    });

    protected readonly fmt = (value: number) => formatMoney(value, this.settings.currency());

    private readonly daily = computed(() => (this.report.hasValue() ? this.report.value().dailySales : []));
    protected readonly dayLabels = computed(() => this.daily().map((d) => this.dayLabel(d.date)));
    protected readonly totalByDay = computed(() => this.daily().map((d) => d.totalAmount));
    protected readonly netByDay = this.totalByDay;
    protected readonly countByDay = computed(() => this.daily().map((d) => d.salesCount));
    protected readonly collectedByDay = computed(() => (this.collections.hasValue() ? this.collections.value().byDay.map((d) => d.netAmount) : []));
    protected readonly methodLabels = computed(() => (this.collections.hasValue() ? this.collections.value().byPaymentMethod.map((m) => m.name) : []));
    protected readonly methodValues = computed(() => (this.collections.hasValue() ? this.collections.value().byPaymentMethod.map((m) => m.netAmount) : []));

    protected readonly ratePercent = computed(() => {
        const rate = this.collections.hasValue() ? this.collections.value().debt.collectionRate : null;

        return rate === null ? null : rate * 100;
    });

    /** Sin venta neta no hay tasa: guion, no un porcentaje inventado. */
    protected readonly rate = computed(() => {
        const percent = this.ratePercent();

        return percent === null ? '—' : `${formatQuantity(percent, 1)} %`;
    });

    /** Rótulo del rango pedido, con hora si la lleva. */
    protected readonly period = computed(() => {
        const range = this.state.range();

        return range ? rangeLabel(range) : '';
    });

    /** Un día de un extremo con hora cubre solo parte del día (RN-11-29). */
    private dayLabel(date: string): string {
        const range = this.state.range();

        return formatLocalDate(date) + (range && isPartialDay(date, range) ? ' (parcial)' : '');
    }

    protected previousPeriod(comparison: SalesComparison): string {
        return rangeLabel({ from: comparison.previousFrom, to: comparison.previousTo, fromTime: comparison.previousFromTime ?? undefined, toTime: comparison.previousToTime ?? undefined });
    }

    /** Con horas los promedios diarios no aplican: guion, no un cero (RN-11-30). */
    protected averageMoney(value: number | null): string {
        return value === null ? '—' : this.money(value);
    }

    protected money(value: number): string {
        return formatMoney(value, this.settings.currency());
    }

    protected qty(value: number): string {
        return formatQuantity(value);
    }

    protected ind(key: string): SalesIndicator | undefined {
        return this.report.hasValue() ? this.report.value().comparison?.indicators.find((i) => i.key === key) : undefined;
    }

    protected prev(key: string, money: boolean): string {
        const indicator = this.ind(key);

        return indicator ? (money ? this.money(indicator.previous) : this.qty(indicator.previous)) : '';
    }

    protected reload(): void {
        this.report.reload();
        this.collections.reload();
    }

    protected download(format: 'xlsx' | 'pdf'): void {
        const range = this.state.range();

        if (!range) {
            return;
        }

        this.downloading.set(format);
        this.api.exportOverview(range, format).subscribe({
            next: (blob) => {
                const link = document.createElement('a');

                link.href = URL.createObjectURL(blob);
                link.download = `informe-integral-${rangeFileName(range)}.${format}`;
                link.click();
                URL.revokeObjectURL(link.href);
                this.downloading.set(null);
            },
            error: (error: ApiError) => {
                this.downloading.set(null);

                if (error.code === 'reports.too_large') {
                    this.notifier.warn('El informe es demasiado grande', 'Supera el máximo de 20 000 ventas. Acote el rango de fechas.');
                } else {
                    this.notifier.error('No se pudo descargar el informe', error.message);
                }
            }
        });
    }
}

export type { SalesReport };
