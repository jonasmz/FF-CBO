import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Notifier } from '@/app/core/notifications/notifier';
import { localDateIn } from '@/app/shared/format/format';
import { LocalDatePipe, MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { ReportsApi } from './reports-api';

const DATE = /^2\d{3}-\d{2}-\d{2}$/;

/** Reporte de ventas por rango de fechas (días del restaurante, ambos incluidos), exportable a Excel. Solo ADMIN. */
@Component({
    selector: 'app-sales-report',
    imports: [ReactiveFormsModule, ButtonModule, InputTextModule, MoneyPipe, QuantityPipe, LocalDatePipe, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Reportes de ventas</h1>
            <p-button label="Exportar a Excel" icon="pi pi-file-excel" styleClass="min-h-[44px]" [disabled]="!range()" [loading]="exporting()" (onClick)="export()" />
        </div>

        <form [formGroup]="form" class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4 mb-4" role="search" (submit)="$event.preventDefault()">
            <div>
                <label for="reportFrom" class="block font-medium mb-2">Desde</label>
                <input pInputText type="date" id="reportFrom" formControlName="from" class="w-full min-h-[44px]" />
            </div>
            <div>
                <label for="reportTo" class="block font-medium mb-2">Hasta</label>
                <input pInputText type="date" id="reportTo" formControlName="to" class="w-full min-h-[44px]" />
            </div>
        </form>

        @if (!range()) {
            <p class="text-muted-color">Elija un rango válido: la fecha inicial no puede ser posterior a la final y el máximo es de 366 días.</p>
        } @else {
            <app-state-view [loading]="report.isLoading()" [error]="report.error()" (retry)="report.reload()">
                @if (report.hasValue()) {
                    @let data = report.value();
                    <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 mb-6">
                        @for (card of cards(); track card.label) {
                            <div class="border border-surface rounded-border p-4">
                                <div class="text-muted-color">{{ card.label }}</div>
                                <div class="text-2xl font-semibold">{{ card.amount === null ? card.text : (card.amount | money) }}</div>
                                @if (card.detail) {
                                    <small class="text-muted-color">{{ card.detail }}</small>
                                }
                            </div>
                        }
                    </div>

                    <div class="grid grid-cols-1 xl:grid-cols-2 gap-6">
                        <section>
                            <h2 class="text-xl! mb-2!">Productos más vendidos</h2>
                            <table class="w-full">
                                <thead>
                                    <tr><th class="text-left">Producto</th><th class="text-right">Cantidad</th><th class="text-right">Importe</th></tr>
                                </thead>
                                <tbody>
                                    @for (product of data.topProducts; track product.menuItemId) {
                                        <tr><td>{{ product.name }}</td><td class="text-right">{{ product.quantity | quantity }}</td><td class="text-right">{{ product.amount | money }}</td></tr>
                                    } @empty {
                                        <tr><td colspan="3" class="text-muted-color py-2">Sin ventas en el período.</td></tr>
                                    }
                                </tbody>
                            </table>
                        </section>
                        <section>
                            <h2 class="text-xl! mb-2!">Ventas por día</h2>
                            <table class="w-full">
                                <thead>
                                    <tr><th class="text-left">Fecha</th><th class="text-right">Ventas</th><th class="text-right">Total</th></tr>
                                </thead>
                                <tbody>
                                    @for (day of data.dailySales; track day.date) {
                                        <tr><td>{{ day.date | localDate }}</td><td class="text-right">{{ day.salesCount }}</td><td class="text-right">{{ day.totalAmount | money }}</td></tr>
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
export class SalesReportPage {
    private readonly api = inject(ReportsApi);
    private readonly notifier = inject(Notifier);

    protected readonly exporting = signal(false);

    protected readonly form = new FormGroup({
        from: new FormControl(monthStart(inject(AppSettings).timeZone()), { nonNullable: true }),
        to: new FormControl(localDateIn(inject(AppSettings).timeZone(), new Date()), { nonNullable: true })
    });

    private readonly values = signal(this.form.getRawValue());

    protected readonly range = computed(() => {
        const { from, to } = this.values();
        const days = (Date.parse(to) - Date.parse(from)) / 86_400_000 + 1;

        return DATE.test(from) && DATE.test(to) && days >= 1 && days <= 366 ? { from, to } : null;
    });

    protected readonly report = rxResource({
        params: () => this.range() ?? undefined,
        stream: ({ params }) => this.api.sales(params.from, params.to)
    });

    protected readonly cards = computed(() => {
        const data = this.report.hasValue() ? this.report.value() : null;

        if (!data) {
            return [];
        }

        const t = data.totals;

        return [
            { label: 'Venta neta', amount: t.netSalesAmount, text: '', detail: `${t.salesCount} ventas completadas` },
            { label: 'Total vendido', amount: t.totalAmount, text: '', detail: 'Antes de anulaciones y cortesías' },
            { label: 'Promedio por venta', amount: t.averageTicketAmount, text: '', detail: '' },
            { label: 'Promedio por día', amount: t.averageDailyAmount, text: '', detail: `${data.days} días` },
            { label: 'Devoluciones (anulaciones)', amount: t.voidAmount, text: '', detail: `${t.voidCount} confirmadas` },
            { label: 'Cortesías', amount: t.courtesyAmount, text: '', detail: `${t.courtesyCount} confirmadas` },
            { label: 'Reintegros', amount: t.refundAmount, text: '', detail: `${t.refundCount} confirmados` },
            { label: 'Más vendido', amount: null, text: data.topProducts[0]?.name ?? '—', detail: '' }
        ];
    });

    constructor() {
        this.form.valueChanges.subscribe(() => this.values.set(this.form.getRawValue()));
    }

    protected export(): void {
        const range = this.range();

        if (!range) {
            return;
        }

        this.exporting.set(true);
        this.api.exportSales(range.from, range.to).subscribe({
            next: (blob) => {
                const link = document.createElement('a');

                link.href = URL.createObjectURL(blob);
                link.download = `reporte-ventas-${range.from}_${range.to}.xlsx`;
                link.click();
                URL.revokeObjectURL(link.href);
                this.exporting.set(false);
            },
            error: () => {
                this.exporting.set(false);
                this.notifier.error('No se pudo exportar el reporte.');
            }
        });
    }
}

function monthStart(timeZone: string): string {
    return localDateIn(timeZone, new Date()).slice(0, 8) + '01';
}
