import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { BAR, WidgetColor } from './widget-color';

/** Widget con valor y barra de progreso (estilo CoreUI «stat B»). `percent` va de 0 a 100; null muestra la barra vacía y un guion. */
@Component({
    selector: 'app-progress-widget',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="border border-surface rounded-border shadow-sm bg-surface-0 dark:bg-surface-900 p-4 h-full">
        <div class="text-muted-color text-sm uppercase tracking-wide">{{ label() }}</div>
        <div class="text-3xl font-semibold leading-tight">{{ value() }}</div>
        <div class="h-2 rounded-full bg-surface-200 dark:bg-surface-700 mt-3 overflow-hidden" role="progressbar" aria-valuemin="0" aria-valuemax="100" [attr.aria-valuenow]="width()" [attr.aria-label]="label()">
            <div class="h-full rounded-full" [class]="bar()" [style.width.%]="width()"></div>
        </div>
        @if (caption()) {
            <small class="text-muted-color block mt-2">{{ caption() }}</small>
        }
    </div>`
})
export class ProgressWidget {
    readonly label = input.required<string>();
    readonly value = input.required<string>();
    readonly percent = input<number | null>(null);
    readonly color = input<WidgetColor>('success');
    readonly caption = input('');

    protected readonly width = computed(() => Math.min(100, Math.max(0, this.percent() ?? 0)));
    protected readonly bar = computed(() => BAR[this.color()]);
}
