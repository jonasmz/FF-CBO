import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { ReportFilterState } from './report-filter-state';
import { ReportRange, fromFieldValue, fromOfField, toFieldValue, toOfField } from './report-range';

/** Barra de filtros común a las secciones de reportes: rango con fecha y hora, atajos y comparación. El contenido extra (descargas) se proyecta. */
@Component({
    selector: 'app-report-filters',
    imports: [ButtonModule, InputTextModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="flex flex-wrap items-end gap-4 mb-4" role="search">
            <div>
                <label for="reportFrom" class="block font-medium mb-2">Desde</label>
                <input pInputText type="datetime-local" id="reportFrom" class="min-h-[44px]" [value]="fromValue()" [attr.aria-invalid]="invalid('from')" [attr.aria-describedby]="invalid('from') ? 'reportRangeError' : null" (change)="onFrom($event)" />
            </div>
            <div>
                <label for="reportTo" class="block font-medium mb-2">Hasta (no incluido)</label>
                <input pInputText type="datetime-local" id="reportTo" class="min-h-[44px]" [value]="toValue()" [attr.aria-invalid]="invalid('to')" [attr.aria-describedby]="invalid('to') ? 'reportRangeError' : null" (change)="onTo($event)" />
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

    protected readonly fromValue = computed(() => fromFieldValue(this.range()));
    protected readonly toValue = computed(() => toFieldValue(this.range()));

    /** Un campo vacío (borrado a medias) no cambia el rango. */
    protected onFrom(event: Event): void {
        const value = (event.target as HTMLInputElement).value;

        if (value) {
            this.state.set(fromOfField(value));
        }
    }

    protected onTo(event: Event): void {
        const value = (event.target as HTMLInputElement).value;

        if (value) {
            this.state.set(toOfField(value));
        }
    }

    protected invalid(field: 'from' | 'to'): boolean {
        return this.state.error()?.field === field;
    }

    protected onCompare(event: Event): void {
        this.state.set({ compare: (event.target as HTMLInputElement).checked });
    }
}
