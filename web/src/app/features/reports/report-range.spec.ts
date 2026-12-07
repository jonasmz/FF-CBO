import { isPartialDay, rangeError, rangeFileName, rangeLabel } from './report-range';

describe('report-range', () => {
    const night = { from: '2026-12-01', fromTime: '17:00', to: '2026-12-02', toTime: '02:00' };

    it('acepta una jornada que cruza la medianoche', () => {
        expect(rangeError(night)).toBeNull();
    });

    it('rechaza un inicio no anterior al fin, con y sin hora', () => {
        expect(rangeError({ from: '2026-12-01', fromTime: '17:00', to: '2026-12-01', toTime: '17:00' })?.field).toBe('toTime');
        expect(rangeError({ from: '2026-12-02', to: '2026-12-01' })?.field).toBe('to');
    });

    it('sin hora el fin llega al final del día de "hasta"', () => {
        expect(rangeError({ from: '2026-12-01', to: '2026-12-01' })).toBeNull();
    });

    it('rotula el rango y el nombre de archivo con hora solo si la lleva', () => {
        expect(rangeLabel(night)).toBe('01/12/2026 17:00 a 02/12/2026 02:00');
        expect(rangeLabel({ from: '2026-12-01', to: '2026-12-02' })).toBe('01/12/2026 a 02/12/2026');
        expect(rangeFileName(night)).toBe('2026-12-01T1700_2026-12-02T0200');
        expect(rangeFileName({ from: '2026-12-01', to: '2026-12-02' })).toBe('2026-12-01_2026-12-02');
    });

    it('marca como parciales los días de los extremos con hora', () => {
        expect(isPartialDay('2026-12-01', night)).toBe(true);
        expect(isPartialDay('2026-12-02', night)).toBe(true);
        expect(isPartialDay('2026-12-01', { from: '2026-12-01', to: '2026-12-02' })).toBe(false);
    });
});
