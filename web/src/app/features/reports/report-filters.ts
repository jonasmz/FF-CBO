import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { DatePickerModule } from '@openng/optimus-ui/datepicker';
import { ReportFilterState } from './report-filter-state';
import { ReportRange, dateOfField, fieldOfDate, fromFieldValue, fromOfField, toFieldValue, toOfField } from './report-range';

/** Barra de filtros común a las secciones de reportes: rango con fecha y hora, atajos y comparación. El contenido extra (descargas) se proyecta. */
@Component({
    selector: 'app-report-filters',
    imports: [ButtonModule, DatePickerModule, FormsModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="flex flex-wrap items-end gap-4 mb-4" role="search">
            <div>
                <label for="reportFrom" class="block font-medium mb-2">Desde</label>
                <p-datepicker inputId="reportFrom" [ngModel]="fromDate()" (ngModelChange)="onFrom($event)" [showTime]="true" hourFormat="24" dateFormat="dd/mm/yy" [showIcon]="true" appendTo="body" [invalid]="invalid('from')" inputStyleClass="min-h-[44px]" placeholder="dd/mm/aaaa hh:mm" />
            </div>
            <div>
                <label for="reportTo" class="block font-medium mb-2">Hasta (no incluido)</label>
                <p-datepicker inputId="reportTo" [ngModel]="toDate()" (ngModelChange)="onTo($event)" [showTime]="true" hourFormat="24" dateFormat="dd/mm/yy" [showIcon]="true" appendTo="body" [invalid]="invalid('to')" inputStyleClass="min-h-[44px]" placeholder="dd/mm/aaaa hh:mm" />
            </div>
            <label class="flex items-center gap-2 min-h-[44px] cursor-pointer">
                <input type="checkbox" class="w-5 h-5" [checked]="state.compare()" (change)="onCompare($event)" />
                Comparar con el período anterior
            </label>
            <div class="ml-auto flex flex-wrap gap-2"><ng-content /></div>
        </div>
        <div class="flex flex-wrap gap-2 mb-4">
            <p-button label="Hoy" size="small" severity="secondary" styleClass="min-h-[44px]" (onClick)="state.shortcut('today')" />
            <p-button label="Ayer" size="small" severity="secondary" styleClass="min-h-[44px]" (onClick)="state.shortcut('yesterday')" />
            <p-button label="Últimos 7 días" size="small" severity="secondary" styleClass="min-h-[44px]" (onClick)="state.shortcut('last7')" />
            <p-button label="Mes actual" size="small" severity="secondary" styleClass="min-h-[44px]" (onClick)="state.shortcut('month')" />
            <p-button label="Mes anterior" size="small" severity="secondary" styleClass="min-h-[44px]" (onClick)="state.shortcut('previousMonth')" />
        </div>
        @if (state.error(); as error) {
            <p id="reportRangeError" role="alert" class="text-red-700 dark:text-red-400 font-medium">{{ error.message }}</p>
        }`
})
export class ReportFilters {
    protected readonly state = inject(ReportFilterState);

    /** Rango pedido en la URL (válido o no): los campos muestran siempre lo que se escribió. */
    private readonly range = computed<ReportRange>(() => {
        const { from, to, fromTime, toTime } = this.state;

        return { from: from(), to: to(), ...(fromTime() ? { fromTime: fromTime() as string } : {}), ...(toTime() ? { toTime: toTime() as string } : {}) };
    });

    protected readonly fromDate = computed(() => dateOfField(fromFieldValue(this.range())));
    protected readonly toDate = computed(() => dateOfField(toFieldValue(this.range())));

    /** Un campo vacío o a medio escribir (sin fecha) no cambia el rango. */
    protected onFrom(date: Date | null): void {
        if (date) {
            this.state.set(fromOfField(fieldOfDate(date)));
        }
    }

    protected onTo(date: Date | null): void {
        if (date) {
            this.state.set(toOfField(fieldOfDate(date)));
        }
    }

    protected invalid(field: 'from' | 'to'): boolean {
        return this.state.error()?.field === field;
    }

    protected onCompare(event: Event): void {
        this.state.set({ compare: (event.target as HTMLInputElement).checked });
    }
}
