import { Injectable, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { AppSettings } from '@/app/core/settings/app-settings';
import { localDateIn } from '@/app/shared/format/format';

const DATE = /^2\d{3}-\d{2}-\d{2}$/;

export function addDays(date: string, days: number): string {
    const moment = new Date(`${date}T00:00:00Z`);

    moment.setUTCDate(moment.getUTCDate() + days);

    return moment.toISOString().slice(0, 10);
}

/** Rango y comparación de los reportes. Viajan en la URL (`from`, `to`, `compare`) y los comparten todas las secciones. */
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

    /** Rango válido (máximo 366 días, ambos extremos incluidos), o null. */
    readonly range = computed(() => {
        const from = this.from();
        const to = this.to();
        const days = (Date.parse(to) - Date.parse(from)) / 86_400_000 + 1;

        return DATE.test(from) && DATE.test(to) && days >= 1 && days <= 366 ? { from, to } : null;
    });

    set(patch: { from?: string; to?: string; compare?: boolean }): void {
        const compare = patch.compare ?? this.compare();

        void this.router.navigate([], {
            relativeTo: this.route,
            queryParams: { from: patch.from ?? this.from(), to: patch.to ?? this.to(), compare: compare ? 'true' : null },
            queryParamsHandling: 'merge',
            replaceUrl: true
        });
    }

    /** Atajos del rango: hoy, ayer, últimos 7 días, mes actual y mes anterior. */
    shortcut(kind: 'today' | 'yesterday' | 'last7' | 'month' | 'previousMonth'): void {
        const today = this.today();
        const monthStart = today.slice(0, 8) + '01';

        switch (kind) {
            case 'today':
                return this.set({ from: today, to: today });
            case 'yesterday':
                return this.set({ from: addDays(today, -1), to: addDays(today, -1) });
            case 'last7':
                return this.set({ from: addDays(today, -6), to: today });
            case 'month':
                return this.set({ from: monthStart, to: today });
            case 'previousMonth': {
                const end = addDays(monthStart, -1);

                return this.set({ from: end.slice(0, 8) + '01', to: end });
            }
        }
    }
}
