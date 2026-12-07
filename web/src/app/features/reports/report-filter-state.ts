import { Injectable, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { AppSettings } from '@/app/core/settings/app-settings';
import { localDateIn } from '@/app/shared/format/format';
import { ReportRange, rangeError } from './report-range';

export function addDays(date: string, days: number): string {
    const moment = new Date(`${date}T00:00:00Z`);

    moment.setUTCDate(moment.getUTCDate() + days);

    return moment.toISOString().slice(0, 10);
}

/** Rango y comparación de los reportes. Viajan en la URL (`from`, `fromTime`, `to`, `toTime`, `compare`) y los comparten todas las secciones. */
@Injectable()
export class ReportFilterState {
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);
    private readonly timeZone = inject(AppSettings).timeZone;
    private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });

    readonly today = computed(() => localDateIn(this.timeZone(), new Date()));
    readonly from = computed(() => this.params().get('from') ?? this.today().slice(0, 8) + '01');
    readonly to = computed(() => this.params().get('to') ?? this.today());
    readonly compare = computed(() => this.params().get('compare') === 'true');
    /** Interruptor **Indicar hora**: muestra los campos de hora. Apagado, el rango se comporta por días completos. */
    readonly timed = signal(!!(this.params().get('fromTime') || this.params().get('toTime')));
    readonly fromTime = computed(() => this.time('fromTime'));
    readonly toTime = computed(() => this.time('toTime'));

    /** Rango pedido en la URL, válido o no. */
    private readonly requested = computed<ReportRange>(() => {
        const fromTime = this.fromTime();
        const toTime = this.toTime();

        return { from: this.from(), to: this.to(), ...(fromTime ? { fromTime } : {}), ...(toTime ? { toTime } : {}) };
    });

    /** Motivo por el que el rango no es válido y el campo donde mostrarlo, o null. */
    readonly error = computed(() => rangeError(this.requested()));

    /** Rango válido (inicio anterior al fin, máximo 366 días), o null. */
    readonly range = computed(() => (this.error() ? null : this.requested()));

    set(patch: { from?: string; to?: string; fromTime?: string | null; toTime?: string | null; compare?: boolean }): void {
        const compare = patch.compare ?? this.compare();
        const fromTime = patch.fromTime === undefined ? this.fromTime() : patch.fromTime;
        const toTime = patch.toTime === undefined ? this.toTime() : patch.toTime;

        void this.router.navigate([], {
            relativeTo: this.route,
            queryParams: {
                from: patch.from ?? this.from(),
                to: patch.to ?? this.to(),
                fromTime: fromTime || null,
                toTime: toTime || null,
                compare: compare ? 'true' : null
            },
            queryParamsHandling: 'merge',
            replaceUrl: true
        });
    }

    /** Una hora mal escrita en la URL no se descarta: llega al validador para mostrar el error en su campo. */
    setTimed(on: boolean): void {
        this.timed.set(on);

        if (!on) {
            this.set({ fromTime: null, toTime: null });
        }
    }

    private time(name: 'fromTime' | 'toTime'): string | null {
        return this.params().get(name) || null;
    }

    /** Atajos del rango: hoy, ayer, últimos 7 días, mes actual y mes anterior. */
    shortcut(kind: 'today' | 'yesterday' | 'last7' | 'month' | 'previousMonth'): void {
        this.timed.set(false);

        const today = this.today();
        const monthStart = today.slice(0, 8) + '01';

        switch (kind) {
            case 'today':
                return this.set({ from: today, to: today, fromTime: null, toTime: null });
            case 'yesterday':
                return this.set({ from: addDays(today, -1), to: addDays(today, -1), fromTime: null, toTime: null });
            case 'last7':
                return this.set({ from: addDays(today, -6), to: today, fromTime: null, toTime: null });
            case 'month':
                return this.set({ from: monthStart, to: today, fromTime: null, toTime: null });
            case 'previousMonth': {
                const end = addDays(monthStart, -1);

                return this.set({ from: end.slice(0, 8) + '01', to: end, fromTime: null, toTime: null });
            }
        }
    }
}
