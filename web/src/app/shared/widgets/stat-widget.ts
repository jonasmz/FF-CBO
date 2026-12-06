import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TrendBadge } from '@/app/shared/trend-badge/trend-badge';
import { Sparkline } from './sparkline';
import { FILLED, WidgetColor } from './widget-color';

/** Widget de estadística a color, con icono, valor, tendencia opcional y línea de tendencia al pie (estilo CoreUI «stat A»). */
@Component({
    selector: 'app-stat-widget',
    imports: [TrendBadge, Sparkline],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="rounded-border shadow-sm overflow-hidden h-full flex flex-col" [class]="classes()">
        <div class="p-4 pb-2 flex-1">
            <div class="flex items-start justify-between gap-2">
                <div>
                    <div class="text-3xl font-semibold leading-tight">{{ value() }}</div>
                    <div class="opacity-90">{{ label() }}</div>
                </div>
                <i [class]="icon() + ' text-2xl opacity-80'" aria-hidden="true"></i>
            </div>
            @if (trend()) {
                <div class="mt-2 inline-flex items-center gap-2 flex-wrap">
                    <span class="bg-white rounded-full px-2"><app-trend-badge [deltaPercent]="deltaPercent()" [higherIsBetter]="higherIsBetter()" /></span>
                    @if (previous()) {
                        <small class="opacity-90">Anterior: {{ previous() }}</small>
                    }
                </div>
            }
            @if (help()) {
                <small class="block opacity-90 mt-1">{{ help() }}</small>
            }
        </div>
        <div class="h-12 px-0 text-white"><app-sparkline [values]="series()" /></div>
    </div>`
})
export class StatWidget {
    readonly label = input.required<string>();
    readonly value = input.required<string>();
    readonly icon = input('pi pi-chart-line');
    readonly color = input<WidgetColor>('primary');
    readonly help = input('');
    readonly series = input<number[]>([]);
    readonly trend = input(false);
    readonly deltaPercent = input<number | null>(null);
    readonly higherIsBetter = input(true);
    readonly previous = input('');

    protected readonly classes = computed(() => FILLED[this.color()]);
}
