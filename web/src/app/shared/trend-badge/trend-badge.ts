import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { formatQuantity } from '@/app/shared/format/format';

/**
 * Variación frente al período anterior: flecha, porcentaje y texto accesible. Verde si mejora y rojo si empeora
 * según `higherIsBetter`; el color nunca es la única señal. Sin porcentaje (previo en 0) muestra un guion.
 */
@Component({
    selector: 'app-trend-badge',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<span [class]="classes()" [attr.aria-label]="label()"
        ><i [class]="icon()" aria-hidden="true"></i> <span aria-hidden="true">{{ text() }}</span></span
    >`
})
export class TrendBadge {
    readonly deltaPercent = input<number | null>(null);
    readonly higherIsBetter = input(true);

    private readonly direction = computed(() => {
        const value = this.deltaPercent();

        return value === null || value === 0 ? 0 : value > 0 ? 1 : -1;
    });

    protected readonly icon = computed(() => (this.direction() > 0 ? 'pi pi-arrow-up' : this.direction() < 0 ? 'pi pi-arrow-down' : 'pi pi-minus'));

    protected readonly text = computed(() => {
        const value = this.deltaPercent();

        return value === null ? '—' : `${formatQuantity(Math.abs(value), 1)} %`;
    });

    protected readonly label = computed(() => {
        const value = this.deltaPercent();

        if (value === null) {
            return 'Sin variación calculable respecto del período anterior';
        }

        return this.direction() === 0 ? 'Sin cambios respecto del período anterior' : `${this.direction() > 0 ? 'Subió' : 'Bajó'} ${formatQuantity(Math.abs(value), 1)} % respecto del período anterior`;
    });

    protected readonly classes = computed(() => {
        const good = this.direction() === 0 ? null : this.direction() > 0 === this.higherIsBetter();
        const color = good === null ? 'text-muted-color' : good ? 'text-green-700 dark:text-green-400' : 'text-red-700 dark:text-red-400';

        return `text-sm font-medium whitespace-nowrap ${color}`;
    });
}
