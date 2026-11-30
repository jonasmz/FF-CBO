import { formatLocalDate, formatMoney, localDateIn } from './format';

describe('formato', () => {
    it('muestra los importes con dos decimales y la moneda', () => {
        expect(formatMoney(11700, 'ARS').replace(/\s/g, ' ')).toBe('$ 11.700,00');
        expect(formatMoney(null, 'ARS')).toBe('');
    });

    it('no corre de día una fecha sin hora', () => {
        expect(formatLocalDate('2026-01-01')).toBe('01/01/2026');
    });

    it('toma el día de la zona del restaurante', () => {
        expect(localDateIn('America/Argentina/Buenos_Aires', new Date('2026-01-01T02:00:00Z'))).toBe('2025-12-31');
    });
});
