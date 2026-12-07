import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { ReportFilterState } from './report-filter-state';

/** Barra de filtros común a las secciones de reportes: rango con atajos, hora opcional y comparación. El contenido extra (descargas) se proyecta. */
@Component({
    selector: 'app-report-filters',
    imports: [ButtonModule, InputTextModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="flex flex-wrap items-end gap-4 mb-4" role="search">
            <div>
                <label for="reportFrom" class="block font-medium mb-2">Desde</label>
                <input pInputText type="date" id="reportFrom" class="min-h-[44px]" [value]="state.from()" [attr.aria-invalid]="invalid('from')" [attr.aria-describedby]="invalid('from') ? 'reportRangeError' : null" (change)="onDate('from', $event)" />
            </div>
            <div>
                <label for="reportTo" class="block font-medium mb-2">Hasta</label>
                <input pInputText type="date" id="reportTo" class="min-h-[44px]" [value]="state.to()" [attr.aria-invalid]="invalid('to')" [attr.aria-describedby]="invalid('to') ? 'reportRangeError' : null" (change)="onDate('to', $event)" />
            </div>
            <label class="flex items-center gap-2 min-h-[44px] cursor-pointer">
                <input type="checkbox" class="w-5 h-5" [checked]="state.timed()" (change)="state.setTimed($any($event.target).checked)" />
                Indicar hora
            </label>
            @if (state.timed()) {
                <div>
                    <label for="reportFromTime" class="block font-medium mb-2">Desde (hora)</label>
                    <input pInputText type="time" id="reportFromTime" class="min-h-[44px]" [value]="state.fromTime() ?? ''" [attr.aria-invalid]="invalid('fromTime')" [attr.aria-describedby]="invalid('fromTime') ? 'reportRangeError' : null" (change)="onTime('fromTime', $event)" />
                    <small class="block text-muted-color mt-1">Vacío: 00:00</small>
                </div>
                <div>
                    <label for="reportToTime" class="block font-medium mb-2">Hasta (hora)</label>
                    <input pInputText type="time" id="reportToTime" class="min-h-[44px]" [value]="state.toTime() ?? ''" [attr.aria-invalid]="invalid('toTime')" [attr.aria-describedby]="invalid('toTime') ? 'reportRangeError' : null" (change)="onTime('toTime', $event)" />
                    <small class="block text-muted-color mt-1">Vacío: fin del día. El fin no se incluye.</small>
                </div>
            }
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

    protected onDate(field: 'from' | 'to', event: Event): void {
        this.state.set({ [field]: (event.target as HTMLInputElement).value });
    }

    protected onTime(field: 'fromTime' | 'toTime', event: Event): void {
        this.state.set({ [field]: (event.target as HTMLInputElement).value || null });
    }

    protected invalid(field: 'from' | 'to' | 'fromTime' | 'toTime'): boolean {
        return this.state.error()?.field === field;
    }

    protected onCompare(event: Event): void {
        this.state.set({ compare: (event.target as HTMLInputElement).checked });
    }
}
