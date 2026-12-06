import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { formatMoney, formatQuantity } from '@/app/shared/format/format';
import { KpiCard } from '@/app/shared/kpi-card/kpi-card';
import { StateView } from '@/app/shared/state-view/state-view';
import { ReportFilterState } from './report-filter-state';
import { ReportFilters } from './report-filters';
import { ReportsApi, SalesIndicator, SalesReport } from './reports-api';

interface Card {
    key: string;
    label: string;
    help: string;
    money: boolean;
    value: (totals: SalesReport['totals']) => number;
}

const CARDS: Card[] = [
    { key: 'netSalesAmount', label: 'Venta neta', help: 'Ventas por fecha de completado, sin anulaciones ni cortesías.', money: true, value: (t) => t.netSalesAmount },
    { key: 'salesCount', label: 'Ventas completadas', help: 'Por fecha de completado.', money: false, value: (t) => t.salesCount },
    { key: 'totalAmount', label: 'Total vendido', help: 'Antes de anulaciones y cortesías.', money: true, value: (t) => t.totalAmount },
    { key: 'averageTicketAmount', label: 'Promedio por venta', help: 'Venta neta por venta completada.', money: true, value: (t) => t.averageTicketAmount },
    { key: 'averageDailyAmount', label: 'Promedio por día', help: 'Venta neta por día del período.', money: true, value: (t) => t.averageDailyAmount },
    { key: 'voidAmount', label: 'Anulaciones de producto', help: 'Confirmadas en el período.', money: true, value: (t) => t.voidAmount },
    { key: 'courtesyAmount', label: 'Cortesías', help: 'Confirmadas en el período.', money: true, value: (t) => t.courtesyAmount },
    { key: 'refundAmount', label: 'Reintegros', help: 'Confirmados en el período.', money: true, value: (t) => t.refundAmount }
];

/** Resumen de reportes: indicadores de ventas con su tendencia frente al período anterior. Solo ADMIN. */
@Component({
    selector: 'app-reports-overview',
    imports: [ReportFilters, KpiCard, StateView, RouterLink, ButtonModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Reportes</h1>
            <nav class="flex flex-wrap gap-4"><a routerLink="collections" queryParamsHandling="preserve" class="underline">Cobros y deudas</a><a routerLink="operations" queryParamsHandling="preserve" class="underline">Caja y compras</a><a routerLink="sales-payments" queryParamsHandling="preserve" class="underline">Ventas y cobros</a><a routerLink="sales" queryParamsHandling="preserve" class="underline">Ventas</a></nav>
        </div>

        <app-report-filters>
            <p-button label="Informe en Excel" icon="pi pi-file-excel" styleClass="min-h-[44px]" [disabled]="!state.range() || !!downloading()" [loading]="downloading() === 'xlsx'" (onClick)="download('xlsx')" />
            <p-button label="Informe en PDF" icon="pi pi-file-pdf" severity="secondary" styleClass="min-h-[44px]" [disabled]="!state.range() || !!downloading()" [loading]="downloading() === 'pdf'" (onClick)="download('pdf')" />
        </app-report-filters>

        @if (state.range()) {
            <app-state-view [loading]="report.isLoading()" [error]="report.error()" (retry)="report.reload()">
                @if (report.hasValue()) {
                    @let comparison = report.value().comparison;
                    @if (comparison) {
                        <p class="text-muted-color mb-4">Comparado con {{ comparison.previousFrom }} a {{ comparison.previousTo }}.</p>
                    }
                    <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
                        @for (card of cards(); track card.key) {
                            <app-kpi-card
                                [label]="card.label"
                                [value]="card.value"
                                [help]="card.help"
                                [trend]="!!card.indicator"
                                [deltaPercent]="card.indicator?.deltaPercent ?? null"
                                [higherIsBetter]="card.indicator?.higherIsBetter ?? true"
                                [previous]="card.previous"
                            />
                        }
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
    protected readonly downloading = signal<'xlsx' | 'pdf' | null>(null);

    protected readonly report = rxResource({
        params: () => {
            const range = this.state.range();

            return range ? { ...range, compare: this.state.compare() } : undefined;
        },
        stream: ({ params }) => this.api.sales(params.from, params.to, params.compare)
    });

    protected readonly cards = computed(() => {
        const data = this.report.hasValue() ? this.report.value() : null;

        if (!data) {
            return [];
        }

        const format = (money: boolean, value: number) => (money ? formatMoney(value, this.settings.currency()) : formatQuantity(value));

        return CARDS.map((card) => {
            const indicator: SalesIndicator | undefined = data.comparison?.indicators.find((i) => i.key === card.key);

            return {
                key: card.key,
                label: card.label,
                help: card.help,
                value: format(card.money, card.value(data.totals)),
                indicator,
                previous: indicator ? format(card.money, indicator.previous) : ''
            };
        });
    });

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
                link.download = `informe-integral-${range.from}_${range.to}.${format}`;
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
