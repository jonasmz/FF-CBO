import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Línea de tendencia mínima en SVG, sin dependencias. Decorativa: el valor y su texto ya están en el widget. */
@Component({
    selector: 'app-sparkline',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<svg viewBox="0 0 100 30" preserveAspectRatio="none" class="block w-full h-full" aria-hidden="true" focusable="false">
        @if (area(); as a) {
            <path [attr.d]="a" fill="currentColor" fill-opacity="0.18" />
            <polyline [attr.points]="line()" fill="none" stroke="currentColor" stroke-width="1.5" vector-effect="non-scaling-stroke" stroke-linejoin="round" />
        }
    </svg>`
})
export class Sparkline {
    readonly values = input.required<number[]>();

    protected readonly line = computed(() => this.points().map(([x, y]) => `${x},${y}`).join(' '));

    protected readonly area = computed(() => {
        const points = this.points();

        return points.length < 2 ? '' : `M0,30 ${points.map(([x, y]) => `L${x},${y}`).join(' ')} L100,30 Z`;
    });

    private readonly points = computed<[number, number][]>(() => {
        const values = this.values();

        if (values.length < 2) {
            return [];
        }

        const min = Math.min(...values);
        const span = Math.max(...values) - min || 1;

        return values.map((v, i) => [(i / (values.length - 1)) * 100, 27 - ((v - min) / span) * 24]);
    });
}
