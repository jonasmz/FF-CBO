/** Formatos de RU-G-13 y RU-G-14. Sin valor, devuelven una cadena vacía. */

const LOCALE = 'es-AR';

type Optional<T> = T | null | undefined;

export function formatMoney(value: Optional<number>, currency: string): string {
    return value === null || value === undefined ? '' : new Intl.NumberFormat(LOCALE, { style: 'currency', currency, minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(value);
}

/** Cantidades vendidas: hasta 3 decimales. Stock, recetas y costos: hasta 4. */
export function formatQuantity(value: Optional<number>, maxDecimals = 3): string {
    return value === null || value === undefined ? '' : new Intl.NumberFormat(LOCALE, { maximumFractionDigits: maxDecimals }).format(value);
}

/** Instante ISO 8601 como `dd/MM/yyyy HH:mm:ss` en la zona indicada. */
export function formatDateTime(value: Optional<string>, timeZone: string): string {
    if (!value) {
        return '';
    }

    const format = new Intl.DateTimeFormat(LOCALE, { timeZone, day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23' });
    const parts = Object.fromEntries(format.formatToParts(new Date(value)).map((part) => [part.type, part.value]));

    return `${parts['day']}/${parts['month']}/${parts['year']} ${parts['hour']}:${parts['minute']}:${parts['second']}`;
}

/** Fecha sin hora `yyyy-MM-dd` de ese instante en la zona indicada. Se compara como texto. */
export function localDateIn(timeZone: string, instant: Date): string {
    const format = new Intl.DateTimeFormat('en-US', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' });
    const parts = Object.fromEntries(format.formatToParts(instant).map((part) => [part.type, part.value]));

    return `${parts['year']}-${parts['month']}-${parts['day']}`;
}

/**
 * Instante ISO 8601 en que empieza, en la zona indicada, el día `yyyy-MM-dd` desplazado `days` días. Sirve para
 * filtrar por fechas campos con hora.
 */
export function startOfDayIn(timeZone: string, date: string, days = 0): string {
    const [year, month, day] = date.split('-').map(Number);
    const midnight = Date.UTC(year, month - 1, day + days);
    const offset = (instant: number) => wallClockIn(timeZone, instant) - instant;

    // El desfase se toma dos veces: el del instante buscado puede no ser el de la medianoche en UTC.
    return new Date(midnight - offset(midnight - offset(midnight))).toISOString();
}

/** La fecha y hora que muestra un reloj de la zona en ese instante, expresada como si fuera UTC. */
function wallClockIn(timeZone: string, instant: number): number {
    const format = new Intl.DateTimeFormat('en-US', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23' });
    const parts = Object.fromEntries(format.formatToParts(instant).map((part) => [part.type, Number(part.value)]));

    return Date.UTC(parts['year'], parts['month'] - 1, parts['day'], parts['hour'], parts['minute'], parts['second']);
}

/** Fecha sin hora `yyyy-MM-dd` como `dd/MM/yyyy`. No pasa por `Date`, que la correría de día según la zona. */
export function formatLocalDate(value: Optional<string>): string {
    if (!value) {
        return '';
    }

    const [year, month, day] = value.split('-');

    return `${day}/${month}/${year}`;
}
