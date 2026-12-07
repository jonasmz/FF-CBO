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

/** Valida el rango como lo hace la API: el inicio es anterior al fin y dura como máximo 366 días. Devuelve el motivo y el campo (Desde o Hasta), o null si es válido. */
export function rangeError(range: ReportRange): { field: 'from' | 'to'; message: string } | null {
    if (!DATE.test(range.from) || !DATE.test(range.to) || (range.fromTime && !TIME.test(range.fromTime)) || (range.toTime && !TIME.test(range.toTime))) {
        return { field: 'from', message: 'Indique fechas y horas válidas.' };
    }

    const start = Date.parse(`${range.from}T${range.fromTime ?? '00:00'}:00Z`);
    const end = range.toTime ? Date.parse(`${range.to}T${range.toTime}:00Z`) : Date.parse(`${range.to}T00:00:00Z`) + DAY_MS;

    if (end <= start) {
        return { field: 'to', message: 'El inicio debe ser anterior al fin.' };
    }

    return end - start > 366 * DAY_MS ? { field: 'to', message: 'El máximo es de 366 días.' } : null;
}

/** Valor del campo **Desde** (`yyyy-MM-ddTHH:mm`). */
export function fromFieldValue(range: ReportRange): string {
    return `${range.from}T${range.fromTime ?? '00:00'}`;
}

/** Valor del campo **Hasta**: sin hora, el fin es el inicio del día siguiente a `to` (el fin no se incluye). */
export function toFieldValue(range: ReportRange): string {
    return range.toTime ? `${range.to}T${range.toTime}` : DATE.test(range.to) ? `${addDays(range.to, 1)}T00:00` : '';
}

/** Valor `yyyy-MM-ddTHH:mm` como fecha del selector. Solo muestra componentes: la zona del navegador no interviene. */
export function dateOfField(value: string): Date | null {
    const match = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})$/.exec(value);

    return match ? new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]), Number(match[4]), Number(match[5])) : null;
}

/** Fecha del selector como valor `yyyy-MM-ddTHH:mm`. */
export function fieldOfDate(date: Date): string {
    const two = (n: number) => String(n).padStart(2, '0');

    return `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}T${two(date.getHours())}:${two(date.getMinutes())}`;
}

/** Del campo **Desde** al rango: la hora `00:00` no se envía. */
export function fromOfField(value: string): { from: string; fromTime: string | null } {
    const [from, time] = value.split('T');

    return { from, fromTime: time === '00:00' ? null : time };
}

/** Del campo **Hasta** al rango: `00:00` es el fin del día anterior, que se pide sin hora. */
export function toOfField(value: string): { to: string; toTime: string | null } {
    const [to, time] = value.split('T');

    return time === '00:00' ? { to: addDays(to, -1), toTime: null } : { to, toTime: time };
}

export function addDays(date: string, days: number): string {
    const moment = new Date(`${date}T00:00:00Z`);

    moment.setUTCDate(moment.getUTCDate() + days);

    return moment.toISOString().slice(0, 10);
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
