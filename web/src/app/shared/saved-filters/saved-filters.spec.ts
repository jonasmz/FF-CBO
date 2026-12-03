import { describe, expect, it } from 'vitest';
import { SAVED_FILTERS_TTL, clearedFilters, parseSavedFilters } from './saved-filters';

describe('parseSavedFilters', () => {
    const now = Date.UTC(2026, 11, 1, 12);
    const saved = (savedAt: number, params: unknown = { status: 'OPEN' }) => JSON.stringify({ savedAt, params });

    it('devuelve los filtros vigentes', () => {
        expect(parseSavedFilters(saved(now - 1000), now)).toEqual({ status: 'OPEN' });
        expect(parseSavedFilters(saved(now - SAVED_FILTERS_TTL), now)).toEqual({ status: 'OPEN' });
    });

    it('descarta los vencidos y los de fecha futura', () => {
        expect(parseSavedFilters(saved(now - SAVED_FILTERS_TTL - 1), now)).toBeNull();
        expect(parseSavedFilters(saved(now + 1), now)).toBeNull();
    });

    it('descarta lo que no sirve', () => {
        expect(parseSavedFilters(null, now)).toBeNull();
        expect(parseSavedFilters('no es json', now)).toBeNull();
        expect(parseSavedFilters(saved(now, {}), now)).toBeNull();
        expect(parseSavedFilters(saved(now, { status: 1 }), now)).toBeNull();
        expect(parseSavedFilters(saved(now, 'texto'), now)).toBeNull();
    });
});

describe('clearedFilters', () => {
    it('pone cada nombre en null', () => {
        expect(clearedFilters(['status', 'from'])).toEqual({ status: null, from: null });
    });
});
