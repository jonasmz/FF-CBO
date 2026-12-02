import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { exhaustMap, timer } from 'rxjs';
import { HealthApi } from '@/app/core/health/health-api';

const CHECK_EVERY_MS = 10_000;

const STATES = {
    up: { icon: 'pi-check-circle text-green-700 dark:text-green-400', text: 'disponible' },
    down: { icon: 'pi-times-circle text-red-700 dark:text-red-400', text: 'no disponible' },
    unknown: { icon: 'pi-minus-circle text-muted-color', text: 'sin comprobar' },
    checking: { icon: 'pi-spinner pi-spin text-muted-color', text: 'comprobando…' }
} as const;

const stateOf = (value: boolean | null | undefined) => STATES[value === undefined ? 'checking' : value === null ? 'unknown' : value ? 'up' : 'down'];

/** Pie con el estado de la API y de su base de datos, que se revisa cada pocos segundos. */
@Component({
    standalone: true,
    selector: 'app-footer',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="layout-footer flex-wrap gap-x-6! gap-y-1!">
        <span>Buena Onda</span>
        <span class="inline-flex flex-wrap items-center justify-center gap-x-6 gap-y-1 text-sm" role="status">
            @let api = stateOf(health()?.api);
            @let database = stateOf(health()?.database);
            <span class="inline-flex items-center gap-2"><i class="pi" [class]="api.icon" aria-hidden="true"></i>API {{ api.text }}</span>
            <span class="inline-flex items-center gap-2"><i class="pi" [class]="database.icon" aria-hidden="true"></i>Base de datos {{ database.text }}</span>
        </span>
    </div>`
})
export class AppFooter {
    private readonly api = inject(HealthApi);

    protected readonly health = toSignal(timer(0, CHECK_EVERY_MS).pipe(exhaustMap(() => this.api.check())));

    protected readonly stateOf = stateOf;
}
