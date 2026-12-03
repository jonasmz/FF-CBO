import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { exhaustMap, map, timer } from 'rxjs';
import { HealthApi } from '@/app/core/health/health-api';
import { AppSettings } from '@/app/core/settings/app-settings';
import { formatDateTime } from '@/app/shared/format/format';

const CHECK_EVERY_MS = 10_000;
const CLOCK_EVERY_MS = 15_000;

const STATES = {
    up: { icon: 'pi-check-circle text-green-700 dark:text-green-400', text: 'disponible' },
    down: { icon: 'pi-times-circle text-red-700 dark:text-red-400', text: 'no disponible' },
    unknown: { icon: 'pi-minus-circle text-muted-color', text: 'sin comprobar' },
    checking: { icon: 'pi-spinner pi-spin text-muted-color', text: 'comprobando…' }
} as const;

const stateOf = (value: boolean | null | undefined) => STATES[value === undefined ? 'checking' : value === null ? 'unknown' : value ? 'up' : 'down'];

/** Pie con la fecha y hora del restaurante a la izquierda, la marca al centro y el estado de la API y su base de datos a la derecha. */
@Component({
    standalone: true,
    selector: 'app-footer',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="layout-footer grid! grid-cols-1 sm:grid-cols-3 gap-x-6! gap-y-1!">
        <span class="text-sm text-muted-color text-center sm:text-left sm:justify-self-start">{{ now() }}</span>
        <span class="text-center">Buena Onda</span>
        <span class="inline-flex flex-wrap items-center justify-center sm:justify-end gap-x-6 gap-y-1 text-sm sm:justify-self-end" role="status">
            @let api = stateOf(health()?.api);
            @let database = stateOf(health()?.database);
            <span class="inline-flex items-center gap-2"><i class="pi" [class]="api.icon" aria-hidden="true"></i>API {{ api.text }}</span>
            <span class="inline-flex items-center gap-2"><i class="pi" [class]="database.icon" aria-hidden="true"></i>Base de datos {{ database.text }}</span>
        </span>
    </div>`
})
export class AppFooter {
    private readonly api = inject(HealthApi);
    private readonly settings = inject(AppSettings);

    protected readonly health = toSignal(timer(0, CHECK_EVERY_MS).pipe(exhaustMap(() => this.api.check())));

    /** Fecha y hora en la zona del restaurante (RU-G-13). */
    protected readonly now = toSignal(timer(0, CLOCK_EVERY_MS).pipe(map(() => formatDateTime(new Date().toISOString(), this.settings.timeZone()))), { initialValue: '' });

    protected readonly stateOf = stateOf;
}
