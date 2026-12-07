import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TrendBadge } from '@/app/shared/trend-badge/trend-badge';
import { ICON_BOX, WidgetColor } from './widget-color';

/** Widget compacto con icono de color, valor y etiqueta (estilo CoreUI «stat C/F»). */
@Component({
    selector: 'app-icon-widget',
    imports: [TrendBadge],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="border border-surface rounded-border shadow-sm bg-surface-0 dark:bg-surface-900 flex items-center gap-4 p-4 h-full">
        <div class="w-14 h-14 rounded-border flex items-center justify-center shrink-0" [class]="box()"><i [class]="icon() + ' text-2xl'" aria-hidden="true"></i></div>
        <div class="min-w-0">
            <div class="text-xl font-semibold leading-tight">{{ value() }}</div>
            <div class="text-muted-color text-sm uppercase tracking-wide">{{ label() }}</div>
            @if (trend()) {
                <app-trend-badge [deltaPercent]="deltaPercent()" [higherIsBetter]="higherIsBetter()" />
            }
            @if (help()) {
                <small class="text-muted-color block">{{ help() }}</small>
            }
        </div>
    </div>`
})
export class IconWidget {
    readonly label = input.required<string>();
    readonly value = input.required<string>();
    readonly icon = input('pi pi-chart-bar');
    readonly color = input<WidgetColor>('primary');
    readonly help = input('');
    readonly trend = input(false);
    readonly deltaPercent = input<number | null>(null);
    readonly higherIsBetter = input(true);

    protected readonly box = computed(() => ICON_BOX[this.color()]);
}
