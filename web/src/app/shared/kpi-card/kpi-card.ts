import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TrendBadge } from '@/app/shared/trend-badge/trend-badge';

/** Indicador: etiqueta, valor ya formateado, texto de ayuda con el criterio y, opcionalmente, la tendencia. */
@Component({
    selector: 'app-kpi-card',
    imports: [TrendBadge],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="border border-surface rounded-border p-4 h-full">
        <div class="text-muted-color">{{ label() }}</div>
        <div class="flex flex-wrap items-baseline gap-2">
            <span class="text-2xl font-semibold">{{ value() }}</span>
            @if (trend()) {
                <app-trend-badge [deltaPercent]="deltaPercent()" [higherIsBetter]="higherIsBetter()" />
            }
        </div>
        @if (trend() && previous()) {
            <small class="text-muted-color block">Anterior: {{ previous() }}</small>
        }
        @if (help()) {
            <small class="text-muted-color block">{{ help() }}</small>
        }
    </div>`
})
export class KpiCard {
    readonly label = input.required<string>();
    readonly value = input.required<string>();
    readonly help = input('');
    /** Si se muestra la tendencia (comparación activa). */
    readonly trend = input(false);
    readonly deltaPercent = input<number | null>(null);
    readonly higherIsBetter = input(true);
    readonly previous = input('');
}
