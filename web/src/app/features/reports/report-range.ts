import { formatLocalDate } from '@/app/shared/format/format';

/** Rango de un reporte: fechas del restaurante, ambas incluidas, con hora opcional `HH:mm` (RN-11-25). */
export interface ReportRange {
    from: string;
    to: string;
    fromTime?: string;
    toTime?: string;
}

const DATE = /^2\d{3}-\d{2}-\d{2}$/;
const TIME = /^([01]\d|2[0-3]):[0-5]\d$/;

const DAY_MS = 86_400_000;

/** Valida el rango como lo hace la API: el inicio es anterior al fin y dura como máximo 366 días. Devuelve el motivo, o null si es válido. */
export function rangeError(range: ReportRange): { field: 'from' | 'to' | 'fromTime' | 'toTime'; message: string } | null {
    if (!DATE.test(range.from) || !DATE.test(range.to)) {
        return { field: 'from', message: 'Indique fechas válidas.' };
    }

    if (range.fromTime && !TIME.test(range.fromTime)) {
        return { field: 'fromTime', message: 'La hora debe tener el formato HH:mm.' };
    }

    if (range.toTime && !TIME.test(range.toTime)) {
        return { field: 'toTime', message: 'La hora debe tener el formato HH:mm.' };
    }

    const start = Date.parse(`${range.from}T${range.fromTime ?? '00:00'}:00Z`);
    const end = range.toTime ? Date.parse(`${range.to}T${range.toTime}:00Z`) : Date.parse(`${range.to}T00:00:00Z`) + DAY_MS;

    if (end <= start) {
        const timed = !!range.fromTime || !!range.toTime;

        return {
            field: timed && range.from === range.to ? 'toTime' : 'to',
            message: timed ? 'El inicio debe ser anterior al fin.' : 'La fecha inicial no puede ser posterior a la final.'
        };
    }

    return end - start > 366 * DAY_MS ? { field: 'to', message: 'El máximo es de 366 días.' } : null;
}

export function hasTime(range: { fromTime?: string | null; toTime?: string | null }): boolean {
    return !!range.fromTime || !!range.toTime;
}

/** Texto del rango: `01/12/2026 17:00 a 02/12/2026 02:00`; sin hora, solo las fechas. Un fin sin hora llega al final del día. */
export function rangeLabel(range: ReportRange): string {
    if (!hasTime(range)) {
        return `${formatLocalDate(range.from)} a ${formatLocalDate(range.to)}`;
    }

    return `${formatLocalDate(range.from)} ${range.fromTime ?? '00:00'} a ${formatLocalDate(range.to)} ${range.toTime ?? '24:00'}`;
}

/** Fragmento del nombre de archivo: `2026-12-01T1700_2026-12-02T0200`; sin hora, solo las fechas. */
export function rangeFileName(range: ReportRange): string {
    const part = (date: string, time: string | undefined) => (time ? `${date}T${time.replace(':', '')}` : date);

    return `${part(range.from, range.fromTime)}_${part(range.to, range.toTime)}`;
}

/** Los días de los extremos quedan parciales cuando el rango lleva hora en ese extremo (RN-11-29). */
export function isPartialDay(date: string, range: ReportRange): boolean {
    return (date === range.from && !!range.fromTime && range.fromTime !== '00:00') || (date === range.to && !!range.toTime);
}
