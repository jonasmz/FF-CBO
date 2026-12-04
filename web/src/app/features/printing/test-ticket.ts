import { TICKET_WIDTH, TicketLine, rule } from '@/app/core/printing/escpos';
import { formatDateTime } from '@/app/shared/format/format';

/**
 * Ticket de prueba: confirma la página de códigos, el ancho, los estilos y el corte (SPEC-F10, etapa 2).
 */
export function testTicketLines(restaurant: string, codePage: number, timeZone: string, printedAt: string): TicketLine[] {
    const ruler = Array.from({ length: TICKET_WIDTH }, (_, index) => String((index + 1) % 10)).join('');

    return [
        { text: restaurant.toUpperCase(), align: 'center', bold: true, tall: true },
        { text: 'Prueba de impresión', align: 'center' },
        { text: rule() },
        { text: `Tabla de caracteres: ${codePage}` },
        { text: 'áéíóú ÁÉÍÓÚ ñÑ üÜ ¿? ¡! ° €' },
        { text: 'Si los acentos salen mal, pruebe otra tabla.' },
        { text: rule() },
        { text: `Ancho (${TICKET_WIDTH} columnas):` },
        { text: ruler },
        { text: 'Texto en negrita', bold: true },
        { text: 'Texto en doble alto', tall: true },
        { text: 'Centrado', align: 'center' },
        { text: 'A la derecha', align: 'right' },
        { text: rule() },
        { text: formatDateTime(printedAt, timeZone), align: 'center' }
    ];
}
