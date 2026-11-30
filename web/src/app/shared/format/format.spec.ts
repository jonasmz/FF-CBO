import { formatLocalDate, formatMoney } from './format';

describe('formato', () => {
    it('muestra los importes con dos decimales y la moneda', () => {
        expect(formatMoney(11700, 'ARS').replace(/\s/g, ' ')).toBe('$ 11.700,00');
        expect(formatMoney(null, 'ARS')).toBe('');
    });

    it('no corre de día una fecha sin hora', () => {
        expect(formatLocalDate('2026-01-01')).toBe('01/01/2026');
    });
});
