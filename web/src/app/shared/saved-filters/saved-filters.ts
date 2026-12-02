import { DestroyRef, inject, Injectable } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, CanActivateFn, ParamMap, Params, Router } from '@angular/router';
import { SessionStore } from '@/app/core/auth/session-store';

/** Cuánto se conservan los filtros de una pantalla desde el último cambio: un turno de trabajo. */
export const SAVED_FILTERS_TTL = 8 * 60 * 60 * 1000;

type FilterParams = Record<string, string>;

/** Pantallas con filtros y los parámetros de la URL que los llevan. */
export const FILTER_VIEWS = {
    sales: ['status', 'table', 'employee', 'from', 'to'],
    menuItems: ['search', 'categoryId', 'isOffered'],
    audit: ['userId', 'eventType', 'entityType', 'entityId', 'operationId', 'from', 'to'],
    reversals: ['tab', 'status']
} as const;

export type FilterView = keyof typeof FILTER_VIEWS;

/** Los filtros guardados que siguen vigentes; `null` si no hay, vencieron o el texto no sirve. */
export function parseSavedFilters(raw: string | null, now: number): FilterParams | null {
    try {
        const saved = JSON.parse(raw ?? 'null') as { savedAt?: unknown; params?: unknown } | null;
        const params = saved?.params;

        if (typeof saved?.savedAt !== 'number' || now < saved.savedAt || now - saved.savedAt > SAVED_FILTERS_TTL || typeof params !== 'object' || params === null) {
            return null;
        }

        const entries = Object.entries(params).filter((entry): entry is [string, string] => typeof entry[1] === 'string' && entry[1] !== '');

        return entries.length > 0 ? Object.fromEntries(entries) : null;
    } catch {
        return null;
    }
}

/** De la URL, solo los filtros que la pantalla usa y que tienen valor. */
export function pickFilters(params: ParamMap, names: readonly string[]): FilterParams {
    return Object.fromEntries(names.flatMap((name) => (params.get(name) ? [[name, params.get(name)!]] : [])));
}

/** Filtros para quitar de la URL: cada nombre con `null`. */
export function clearedFilters(names: readonly string[]): Params {
    return Object.fromEntries(names.map((name) => [name, null]));
}

/**
 * Guarda en este navegador los filtros de cada pantalla, por usuario, para recuperarlos al volver (RU-G-17).
 * Sin almacenamiento disponible, las pantallas funcionan igual sin recordar nada.
 */
@Injectable({ providedIn: 'root' })
export class SavedFilters {
    private readonly session = inject(SessionStore);

    read(view: FilterView): FilterParams | null {
        const key = this.key(view);

        try {
            return key === null ? null : parseSavedFilters(localStorage.getItem(key), Date.now());
        } catch {
            return null;
        }
    }

    /** Sin filtros, olvida los guardados. Si no cambiaron, conserva la fecha para que venzan a su hora. */
    write(view: FilterView, params: FilterParams): void {
        const key = this.key(view);

        if (key === null) {
            return;
        }

        try {
            if (Object.keys(params).length === 0) {
                localStorage.removeItem(key);
            } else if (JSON.stringify(this.read(view)) !== JSON.stringify(params)) {
                localStorage.setItem(key, JSON.stringify({ savedAt: Date.now(), params }));
            }
        } catch {
            // Sin almacenamiento: no se recuerdan.
        }
    }

    private key(view: FilterView): string | null {
        const user = this.session.user();

        return user ? `buena-onda.filters.${user.userId}.${view}` : null;
    }
}

/** Al entrar sin filtros en la URL, la completa con los guardados. Con alguno en la dirección, esa manda. */
export function restoreFilters(view: FilterView): CanActivateFn {
    return (route, state) => {
        const saved = inject(SavedFilters).read(view);

        if (!saved || FILTER_VIEWS[view].some((name) => route.queryParamMap.has(name))) {
            return true;
        }

        const tree = inject(Router).parseUrl(state.url);

        tree.queryParams = { ...tree.queryParams, ...saved };

        return tree;
    };
}

/** Guarda los filtros de la URL cada vez que cambian. Se llama desde el constructor de la pantalla. */
export function keepFilters(view: FilterView): void {
    const saved = inject(SavedFilters);

    inject(ActivatedRoute)
        .queryParamMap.pipe(takeUntilDestroyed(inject(DestroyRef)))
        .subscribe((params) => saved.write(view, pickFilters(params, FILTER_VIEWS[view])));
}
