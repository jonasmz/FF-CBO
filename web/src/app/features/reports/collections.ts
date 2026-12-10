import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { TableModule } from '@openng/optimus-ui/table';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { formatMoney } from '@/app/shared/format/format';
import { LocalDatePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { Chart } from '@/app/shared/chart/chart';
import { IconWidget } from '@/app/shared/widgets/icon-widget';
import { StateView } from '@/app/shared/state-view/state-view';
import { ReportFilterState } from './report-filter-state';
import { ReportFilters } from './report-filters';
import { isPartialDay } from './report-range';
import { ReportsApi } from './reports-api';

/** Cobros del período y deuda abierta de hoy (por antigüedad y por empleado). Solo ADMIN. */
@Component({
    selector: 'app-collections',
    imports: [TableModule, RouterLink, ButtonModule, MessageModule, MoneyPipe, LocalDatePipe, IconWidget, StateView, ReportFilters, Chart],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Cobros y deudas</h1>
            <a routerLink=".." queryParamsHandling="preserve" class="underline">Volver al resumen</a>
        </div>

        <app-report-filters>
            <p-button label="Deudas en Excel" icon="pi pi-file-excel" styleClass="min-h-[44px]" [disabled]="!!downloading()" [loading]="downloading() === 'xlsx'" (onClick)="download('xlsx')" />
            <p-button label="Deudas en PDF" icon="pi pi-file-pdf" severity="secondary" styleClass="min-h-[44px]" [disabled]="!!downloading()" [loading]="downloading() === 'pdf'" (onClick)="download('pdf')" />
        </app-report-filters>

        @if (state.range()) {
            <app-state-view [loading]="report.isLoading()" [error]="report.error()" (retry)="report.reload()">
                @if (report.hasValue()) {
                    @let data = report.value();
                    @let debt = data.debt;

                    @if (debt.openCount > 0) {
                        <p-message severity="warn" styleClass="mb-4">
                            Hay {{ debt.openCount }} {{ debt.openCount === 1 ? 'venta con deuda' : 'ventas con deuda' }} por {{ debt.openAmount | money }}.
                            <a routerLink="/sales" [queryParams]="{ status: 'DEBT' }" class="underline ml-2">Ver ventas con deuda</a>
                        </p-message>
                    }

                    <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 mb-6">
                        <app-icon-widget icon="pi pi-wallet" color="success" label="Cobrado neto" [value]="money(data.collected.netAmount)" help="Por fecha de cobro, menos devoluciones de dinero." />
                        <app-icon-widget icon="pi pi-percentage" color="info" label="Tasa de cobro" [value]="rate()" help="Cobrado de las ventas del período entre su venta neta." />
                        <app-icon-widget icon="pi pi-exclamation-triangle" color="danger" label="Deuda abierta" [value]="money(debt.openAmount)" [help]="'A hoy (' + debt.asOf + '), sin importar el período.'" />
                        <app-icon-widget icon="pi pi-file-edit" color="warning" label="Deuda generada" [value]="money(debt.generatedAmount)" [help]="debt.generatedCount + ' ventas del período con saldo.'" />
                        <app-icon-widget icon="pi pi-history" color="primary" label="Cobro de deuda anterior" [value]="money(debt.debtCollectedAmount)" help="Cobrado en el período de ventas de períodos previos." />
                    </div>

                    <div class="grid grid-cols-1 xl:grid-cols-2 gap-6 mb-6">
                        <app-chart title="Cobrado por medio de pago" type="doughnut" categoryLabel="Medio" [labels]="methodLabels()" [series]="[{ label: 'Cobrado neto', data: methodValues() }]" [format]="fmt" />
                    </div>

                    <div class="grid grid-cols-1 xl:grid-cols-2 gap-6">
                        <section>
                            <h2 class="text-xl! mb-2!">Cobrado por medio de pago</h2>
                            <p-table [value]="data.byPaymentMethod">
<ng-template #header><tr><th>Medio</th><th class="text-right!">Cobrado</th><th class="text-right!">Devuelto</th><th class="text-right!">Neto</th></tr></ng-template>
<ng-template #body let-row><tr><td>{{ row.name }}</td><td class="text-right!">{{ row.paidAmount | money }}</td><td class="text-right!">{{ row.refundedAmount | money }}</td><td class="text-right!">{{ row.netAmount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="4" class="text-center! text-muted-color">Sin cobros en el período.</td></tr></ng-template>
</p-table>
                        </section>
                        <section>
                            <h2 class="text-xl! mb-2!">Cobrado por día</h2>
                            <p-table [value]="data.byDay">
<ng-template #header><tr><th>Fecha</th><th class="text-right!">Cobrado</th><th class="text-right!">Devuelto</th><th class="text-right!">Neto</th></tr></ng-template>
<ng-template #body let-row><tr><td>{{ row.date | localDate }}@if (isPartial(row.date)) { <span class="text-muted-color"> (parcial)</span> }</td><td class="text-right!">{{ row.paidAmount | money }}</td><td class="text-right!">{{ row.refundedAmount | money }}</td><td class="text-right!">{{ row.netAmount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="4" class="text-center! text-muted-color">Sin cobros en el período.</td></tr></ng-template>
</p-table>
                        </section>
                        <section>
                            <h2 class="text-xl! mb-2!">Deuda por antigüedad</h2>
                            <p-table [value]="debt.byAge">
<ng-template #header><tr><th>Tramo</th><th class="text-right!">Ventas</th><th class="text-right!">Importe</th></tr></ng-template>
<ng-template #body let-row><tr><td>{{ row.label }}</td><td class="text-right!">{{ row.count }}</td><td class="text-right!">{{ row.amount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="3" class="text-center! text-muted-color">No hay deuda abierta.</td></tr></ng-template>
</p-table>
                        </section>
                        <section>
                            <h2 class="text-xl! mb-2!">Deuda por empleado</h2>
                            <p-table [value]="debt.byEmployee">
<ng-template #header><tr><th>Empleado</th><th class="text-right!">Ventas</th><th class="text-right!">Importe</th></tr></ng-template>
<ng-template #body let-row><tr><td>{{ row.label }}</td><td class="text-right!">{{ row.count }}</td><td class="text-right!">{{ row.amount | money }}</td></tr></ng-template>
<ng-template #emptymessage><tr><td colspan="3" class="text-center! text-muted-color">No hay deuda abierta.</td></tr></ng-template>
</p-table>
                        </section>
                    </div>
                }
            </app-state-view>
        }
    </div>`
})
export class Collections {
    private readonly api = inject(ReportsApi);
    private readonly settings = inject(AppSettings);
    private readonly notifier = inject(Notifier);

    protected readonly state = inject(ReportFilterState);
    protected readonly downloading = signal<'xlsx' | 'pdf' | null>(null);

    protected readonly report = rxResource({
        params: () => this.state.range() ?? undefined,
        stream: ({ params }) => this.api.collections(params)
    });

    /** Sin venta neta no hay tasa: guion, no un porcentaje inventado. */
    protected readonly rate = computed(() => {
        const rate = this.report.hasValue() ? this.report.value().debt.collectionRate : null;

        return rate === null ? '—' : `${(rate * 100).toLocaleString('es', { maximumFractionDigits: 1 })} %`;
    });

    protected readonly fmt = (value: number) => formatMoney(value, this.settings.currency());
    protected readonly methodLabels = computed(() => (this.report.hasValue() ? this.report.value().byPaymentMethod.map((m) => m.name) : []));
    protected readonly methodValues = computed(() => (this.report.hasValue() ? this.report.value().byPaymentMethod.map((m) => m.netAmount) : []));

    /** Un día de un extremo con hora cubre solo parte del día (RN-11-29). */
    protected isPartial(date: string): boolean {
        const range = this.state.range();

        return !!range && isPartialDay(date, range);
    }

    protected money(value: number): string {
        return formatMoney(value, this.settings.currency());
    }

    protected download(format: 'xlsx' | 'pdf'): void {
        this.downloading.set(format);
        this.api.exportDebts(format).subscribe({
            next: (blob) => {
                const link = document.createElement('a');

                link.href = URL.createObjectURL(blob);
                link.download = `deudas-${this.state.today()}.${format}`;
                link.click();
                URL.revokeObjectURL(link.href);
                this.downloading.set(null);
            },
            error: (error: ApiError) => {
                this.downloading.set(null);
                this.notifier.error('No se pudo descargar el informe de deudas', error.message);
            }
        });
    }
}
