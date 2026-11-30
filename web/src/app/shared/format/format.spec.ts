import { formatLocalDate, formatMoney, localDateIn, startOfDayIn } from './format';

describe('formato', () => {
    it('muestra los importes con dos decimales y la moneda', () => {
        expect(formatMoney(11700, 'ARS').replace(/\s/g, ' ')).toBe('$ 11.700,00');
        expect(formatMoney(null, 'ARS')).toBe('');
    });

    it('no corre de día una fecha sin hora', () => {
        expect(formatLocalDate('2026-01-01')).toBe('01/01/2026');
    });

    it('empieza el día a la medianoche de la zona', () => {
        expect(startOfDayIn('America/Argentina/Buenos_Aires', '2026-11-30')).toBe('2026-11-30T03:00:00.000Z');
        expect(startOfDayIn('America/Argentina/Buenos_Aires', '2026-11-30', 1)).toBe('2026-12-01T03:00:00.000Z');
        // Con cambio de horario, el desfase es el de cada medianoche.
        expect(startOfDayIn('America/New_York', '2026-03-08')).toBe('2026-03-08T05:00:00.000Z');
        expect(startOfDayIn('America/New_York', '2026-03-08', 1)).toBe('2026-03-09T04:00:00.000Z');
    });

    it('toma el día de la zona del restaurante', () => {
        expect(localDateIn('America/Argentina/Buenos_Aires', new Date('2026-01-01T02:00:00Z'))).toBe('2025-12-31');
    });
});
