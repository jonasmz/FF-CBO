import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TICKET_WIDTH, TicketLine } from '@/app/core/printing/escpos';

/** Vista previa de un ticket: las mismas líneas que se imprimen, en 48 columnas (SPEC-F10). */
@Component({
    selector: 'app-ticket-preview',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="mx-auto w-fit max-w-full overflow-x-auto rounded border border-surface bg-white text-black p-4 shadow-sm" role="img" [attr.aria-label]="label()">
        <div class="font-mono text-xs leading-snug overflow-hidden" [style.width.ch]="width" aria-hidden="true">
            @for (line of lines(); track $index) {
                <div class="whitespace-pre" [class.font-bold]="line.bold" [class.text-center]="line.align === 'center'" [class.text-right]="line.align === 'right'" [class.tall]="line.tall">{{ line.text || ' ' }}</div>
            }
        </div>
    </div>`,
    styles: `
        /* Doble alto: el doble de tamaño, comprimido a la mitad de ancho para seguir ocupando 48 columnas. */
        .tall {
            font-size: 2em;
            line-height: 1.25;
            transform: scaleX(0.5);
            transform-origin: left;
            width: 200%;
        }
    `
})
export class TicketPreview {
    readonly lines = input.required<readonly TicketLine[]>();

    /** Texto para lectores de pantalla. */
    readonly label = input('Vista previa del ticket');

    protected readonly width = TICKET_WIDTH;
}
