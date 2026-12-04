/** Columnas de una línea con la fuente A en papel de 80 mm (SPEC-F10). */
export const TICKET_WIDTH = 48;

/**
 * Número de la página de códigos PC858 para `ESC t n`. Depende del firmware: se confirma con la impresión de
 * prueba (SPEC-F10, etapa 2).
 */
export const CODE_PAGE_PC858 = 19;

/** Línea de un ticket. `text` ya viene armado a lo sumo en {@link TICKET_WIDTH} columnas. */
export interface TicketLine {
    text: string;
    align?: 'left' | 'center' | 'right';
    bold?: boolean;
    /** Doble alto; el ancho no cambia. */
    tall?: boolean;
}

export interface RenderOptions {
    codePage?: number;
    /** Pulso al cajón de dinero antes de imprimir. */
    openDrawer?: boolean;
}

const ESC = 0x1b;
const GS = 0x1d;
const LF = 0x0a;

/** Caracteres de PC858 fuera de ASCII que usa el castellano, y el euro. */
const PC858: Record<string, number> = {
    á: 0xa0,
    é: 0x82,
    í: 0xa1,
    ó: 0xa2,
    ú: 0xa3,
    ü: 0x81,
    ñ: 0xa4,
    Á: 0xb5,
    É: 0x90,
    Í: 0xd6,
    Ó: 0xe0,
    Ú: 0xe9,
    Ü: 0x9a,
    Ñ: 0xa5,
    '¿': 0xa8,
    '¡': 0xad,
    º: 0xa7,
    ª: 0xa6,
    '°': 0xf8,
    '·': 0xfa,
    '€': 0xd5
};

/** Texto en bytes PC858. Lo que no está se reemplaza por su versión sin acento, o por `?`. */
export function encodePc858(text: string): number[] {
    const bytes: number[] = [];

    for (const char of text) {
        const code = char.charCodeAt(0);

        if (code >= 0x20 && code < 0x7f) {
            bytes.push(code);
        } else if (PC858[char] !== undefined) {
            bytes.push(PC858[char]);
        } else if (/\s/.test(char)) {
            bytes.push(0x20);
        } else {
            const plain = char.normalize('NFD').replace(/[̀-ͯ]/g, '');
            const fallback = plain.charCodeAt(0);

            bytes.push(plain.length > 0 && fallback >= 0x20 && fallback < 0x7f ? fallback : 0x3f);
        }
    }

    return bytes;
}

/** Comandos para abrir el cajón conectado a la impresora (pin 2). */
export function drawerPulse(): number[] {
    return [ESC, 0x70, 0x00, 0x19, 0xfa];
}

/** Bytes ESC/POS del ticket: inicializa, imprime las líneas, avanza y corta. */
export function renderTicket(lines: readonly TicketLine[], options: RenderOptions = {}): Uint8Array {
    const bytes: number[] = [ESC, 0x40, ESC, 0x74, options.codePage ?? CODE_PAGE_PC858];

    if (options.openDrawer) {
        bytes.push(...drawerPulse());
    }

    for (const line of lines) {
        bytes.push(ESC, 0x61, line.align === 'center' ? 1 : line.align === 'right' ? 2 : 0);
        bytes.push(ESC, 0x45, line.bold ? 1 : 0);
        bytes.push(GS, 0x21, line.tall ? 0x01 : 0x00);
        bytes.push(...encodePc858(line.text), LF);
    }

    // Vuelve al estilo normal, avanza hasta la cuchilla y hace un corte parcial.
    bytes.push(ESC, 0x61, 0, ESC, 0x45, 0, GS, 0x21, 0x00, GS, 0x56, 0x42, 0x04);

    return Uint8Array.from(bytes);
}

/** Corta el texto en líneas de `width` columnas sin partir palabras, salvo las más largas que una línea. */
export function wrap(text: string, width = TICKET_WIDTH): string[] {
    const lines: string[] = [];
    let current = '';

    for (const word of text.trim().split(/\s+/).filter(Boolean)) {
        let rest = word;

        while (rest.length > width) {
            if (current) {
                lines.push(current);
                current = '';
            }

            lines.push(rest.slice(0, width));
            rest = rest.slice(width);
        }

        if (!rest) {
            continue;
        }

        if (!current) {
            current = rest;
        } else if (current.length + 1 + rest.length <= width) {
            current += ` ${rest}`;
        } else {
            lines.push(current);
            current = rest;
        }
    }

    if (current) {
        lines.push(current);
    }

    return lines.length > 0 ? lines : [''];
}

/**
 * Texto a la izquierda y valor a la derecha. Si el texto ocupa varias líneas, el valor va en la última; si no
 * entra en ella, en una línea propia.
 */
export function columns(left: string, right: string, width = TICKET_WIDTH): string[] {
    const lines = wrap(left, width);
    const last = lines[lines.length - 1];

    if (last.length + 1 + right.length <= width) {
        lines[lines.length - 1] = last + ' '.repeat(width - last.length - right.length) + right;
    } else {
        lines.push(right.padStart(width));
    }

    return lines;
}

/** Línea divisoria. */
export function rule(width = TICKET_WIDTH): string {
    return '-'.repeat(width);
}
