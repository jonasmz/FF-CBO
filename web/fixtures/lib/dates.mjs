// Fechas sin hora, relativas al día de la carga en la zona del restaurante (Restaurant:TimeZone).
const format = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'America/Argentina/Buenos_Aires',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit'
});

export function daysFromToday(days) {
    return format.format(new Date(Date.now() + days * 24 * 60 * 60 * 1000));
}
