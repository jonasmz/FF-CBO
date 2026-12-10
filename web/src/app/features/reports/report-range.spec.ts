import { dateOfField, fieldOfDate, fromFieldValue, fromOfField, isPartialDay, rangeError, rangeFileName, rangeLabel, toFieldValue, toOfField } from './report-range';

describe('report-range', () => {
    const night = { from: '2026-12-01', fromTime: '17:00', to: '2026-12-02', toTime: '02:00' };

    it('acepta una jornada que cruza la medianoche', () => {
        expect(rangeError(night)).toBeNull();
    });

    it('rechaza un inicio no anterior al fin, con y sin hora', () => {
        expect(rangeError({ from: '2026-12-01', fromTime: '17:00', to: '2026-12-01', toTime: '17:00' })?.field).toBe('to');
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

    it('convierte los campos de fecha y hora al rango sin enviar 00:00', () => {
        expect(fromOfField('2026-12-01T17:00')).toEqual({ from: '2026-12-01', fromTime: '17:00' });
        expect(fromOfField('2026-12-01T00:00')).toEqual({ from: '2026-12-01', fromTime: null });
        expect(toOfField('2026-12-02T02:00')).toEqual({ to: '2026-12-02', toTime: '02:00' });
        expect(toOfField('2026-12-02T00:00')).toEqual({ to: '2026-12-01', toTime: null });
    });

    it('muestra el fin de un día completo como las 00:00 del día siguiente', () => {
        expect(fromFieldValue({ from: '2026-12-01', to: '2026-12-31' })).toBe('2026-12-01T00:00');
        expect(toFieldValue({ from: '2026-12-01', to: '2026-12-31' })).toBe('2027-01-01T00:00');
        expect(toFieldValue(night)).toBe('2026-12-02T02:00');
    });

    it('ida y vuelta entre el valor del campo y la fecha del selector, a las 24 h', () => {
        expect(fieldOfDate(dateOfField('2026-12-01T17:05')!)).toBe('2026-12-01T17:05');
        expect(dateOfField('2026-12-01T23:30')?.getHours()).toBe(23);
        expect(dateOfField('')).toBeNull();
    });
});
