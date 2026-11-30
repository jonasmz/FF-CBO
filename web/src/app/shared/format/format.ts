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

/** Instante ISO 8601 como `dd/MM/yyyy HH:mm` en la zona indicada. */
export function formatDateTime(value: Optional<string>, timeZone: string): string {
    if (!value) {
        return '';
    }

    const format = new Intl.DateTimeFormat(LOCALE, { timeZone, day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
    const parts = Object.fromEntries(format.formatToParts(new Date(value)).map((part) => [part.type, part.value]));

    return `${parts['day']}/${parts['month']}/${parts['year']} ${parts['hour']}:${parts['minute']}`;
}

/** Fecha sin hora `yyyy-MM-dd` de ese instante en la zona indicada. Se compara como texto. */
export function localDateIn(timeZone: string, instant: Date): string {
    const format = new Intl.DateTimeFormat('en-US', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' });
    const parts = Object.fromEntries(format.formatToParts(instant).map((part) => [part.type, part.value]));

    return `${parts['year']}-${parts['month']}-${parts['day']}`;
}

/** Fecha sin hora `yyyy-MM-dd` como `dd/MM/yyyy`. No pasa por `Date`, que la correría de día según la zona. */
export function formatLocalDate(value: Optional<string>): string {
    if (!value) {
        return '';
    }

    const [year, month, day] = value.split('-');

    return `${day}/${month}/${year}`;
}
