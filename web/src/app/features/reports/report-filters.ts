import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { ReportFilterState } from './report-filter-state';

/** Barra de filtros común a las secciones de reportes: rango con atajos y comparación. El contenido extra (descargas) se proyecta. */
@Component({
    selector: 'app-report-filters',
    imports: [ButtonModule, InputTextModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="flex flex-wrap items-end gap-4 mb-4" role="search">
            <div>
                <label for="reportFrom" class="block font-medium mb-2">Desde</label>
                <input pInputText type="date" id="reportFrom" class="min-h-[44px]" [value]="state.from()" (change)="onDate('from', $event)" />
            </div>
            <div>
                <label for="reportTo" class="block font-medium mb-2">Hasta</label>
                <input pInputText type="date" id="reportTo" class="min-h-[44px]" [value]="state.to()" (change)="onDate('to', $event)" />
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
        @if (!state.range()) {
            <p class="text-muted-color">Elija un rango válido: la fecha inicial no puede ser posterior a la final y el máximo es de 366 días.</p>
        }`
})
export class ReportFilters {
    protected readonly state = inject(ReportFilterState);

    protected onDate(field: 'from' | 'to', event: Event): void {
        this.state.set({ [field]: (event.target as HTMLInputElement).value });
    }

    protected onCompare(event: Event): void {
        this.state.set({ compare: (event.target as HTMLInputElement).checked });
    }
}
