import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { ChartModule } from '@openng/optimus-ui/chart';
import { TableModule } from '@openng/optimus-ui/table';

export type ChartKind = 'bar' | 'line' | 'doughnut' | 'horizontalBar';

export interface ChartSeries {
    label: string;
    data: number[];
}

/** Colores categóricos que se distinguen en tema claro y oscuro; el primero sigue al color primario del tema. */
const PALETTE = ['#2563eb', '#f59e0b', '#10b981', '#ef4444', '#8b5cf6', '#06b6d4', '#ec4899', '#84cc16'];

/**
 * Envoltorio de `p-chart` (Optimus UI sobre chart.js): barras, líneas, dona y barras horizontales con los colores del tema.
 * Cada gráfico lleva un resumen accesible y, desplegable, la tabla equivalente con los mismos datos.
 */
@Component({
    selector: 'app-chart',
    imports: [ChartModule, TableModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<figure class="m-0">
        <figcaption class="font-semibold mb-2">{{ title() }}</figcaption>
        @if (labels().length) {
            <p-chart [type]="chartType()" [data]="data()" [options]="options()" [height]="height()" width="100%" [ariaLabel]="title() + '. ' + summary()" />
            <p class="text-muted-color mt-2 mb-0">{{ summary() }}</p>
            <details class="mt-2">
                <summary class="cursor-pointer min-h-[44px] flex items-center">Ver datos</summary>
                <p-table [value]="labels()">
                    <ng-template #header>
                        <tr>
                            <th>{{ categoryLabel() }}</th>
                            @for (s of series(); track s.label) {
                                <th class="text-right!">{{ s.label }}</th>
                            }
                        </tr>
                    </ng-template>
                    <ng-template #body let-label let-i="rowIndex">
                        <tr>
                            <td>{{ label }}</td>
                            @for (s of series(); track s.label) {
                                <td class="text-right!">{{ format()(s.data[i]) }}</td>
                            }
                        </tr>
                    </ng-template>
                </p-table>
            </details>
        } @else {
            <p class="text-muted-color">Sin datos en el período.</p>
        }
    </figure>`
})
export class Chart {
    readonly title = input.required<string>();
    readonly type = input<ChartKind>('bar');
    readonly labels = input.required<string[]>();
    readonly series = input.required<ChartSeries[]>();
    readonly categoryLabel = input('Categoría');
    /** Formato de los valores en la tabla, el resumen y la ayuda emergente. */
    readonly format = input<(value: number) => string>((value) => String(value));
    readonly height = input('280px');

    /** Se incrementa al cambiar el tema para recalcular colores. */
    private readonly themeVersion = signal(0);

    constructor() {
        const observer = new MutationObserver(() => this.themeVersion.update((v) => v + 1));

        observer.observe(document.documentElement, { attributes: true, attributeFilter: ['class'] });
        inject(DestroyRef).onDestroy(() => observer.disconnect());
    }

    protected readonly chartType = computed(() => (this.type() === 'horizontalBar' ? 'bar' : this.type()) as 'bar' | 'line' | 'doughnut');

    protected readonly summary = computed(() => {
        const labels = this.labels();
        const first = this.series()[0];

        if (!first || !labels.length) {
            return '';
        }

        const total = first.data.reduce((sum, value) => sum + value, 0);
        const top = first.data.indexOf(Math.max(...first.data));

        return `${first.label}: total ${this.format()(total)}; el mayor valor es ${labels[top]} con ${this.format()(first.data[top])}.`;
    });

    protected readonly data = computed(() => {
        this.themeVersion();

        const doughnut = this.type() === 'doughnut';

        return {
            labels: this.labels(),
            datasets: this.series().map((s, i) => ({
                label: s.label,
                data: s.data,
                backgroundColor: doughnut ? s.data.map((_, j) => PALETTE[j % PALETTE.length]) : PALETTE[i % PALETTE.length],
                borderColor: this.type() === 'line' ? PALETTE[i % PALETTE.length] : doughnut ? this.css('--p-content-background', '#fff') : undefined,
                tension: 0.2,
                maxBarThickness: 56,
                borderRadius: 4
            }))
        };
    });

    protected readonly options = computed(() => {
        this.themeVersion();

        const text = this.css('--p-text-color', '#334155');
        const muted = this.css('--p-text-muted-color', '#64748b');
        const border = this.css('--p-content-border-color', '#e2e8f0');
        const format = this.format();
        const type = this.type();
        const horizontal = type === 'horizontalBar';
        const value = (ctx: { parsed: unknown; raw: unknown }) => format(typeof ctx.raw === 'number' ? ctx.raw : 0);

        return {
            maintainAspectRatio: false,
            indexAxis: horizontal ? 'y' : 'x',
            plugins: {
                legend: { display: type === 'doughnut' || this.series().length > 1, labels: { color: text } },
                tooltip: { callbacks: { label: (ctx: { dataset: { label?: string }; parsed: unknown; raw: unknown }) => `${ctx.dataset.label ?? ''}: ${value(ctx)}` } }
            },
            scales:
                type === 'doughnut'
                    ? {}
                    : horizontal
                      ? {
                            // El eje de categorías es el vertical: sin `callback` propio, para que muestre las etiquetas.
                            x: { beginAtZero: true, ticks: { color: muted, callback: (v: number | string) => format(Number(v)) }, grid: { color: border } },
                            y: { ticks: { color: muted }, grid: { color: border } }
                        }
                      : {
                            x: { ticks: { color: muted }, grid: { color: border } },
                            y: { beginAtZero: true, ticks: { color: muted, callback: (v: number | string) => format(Number(v)) }, grid: { color: border } }
                        }
        };
    });

    private css(name: string, fallback: string): string {
        return getComputedStyle(document.documentElement).getPropertyValue(name).trim() || fallback;
    }
}
