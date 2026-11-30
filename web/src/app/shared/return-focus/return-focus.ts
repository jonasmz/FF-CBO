import { Directive, ElementRef, inject, DOCUMENT, DestroyRef } from '@angular/core';
import { DialogModule } from '@openng/optimus-ui/dialog';

/**
 * Devuelve el foco al control que abrió el diálogo cuando este se destruye. La librería no lo hace, y sin
 * esto el recorrido con teclado vuelve a empezar desde el principio de la página.
 */
@Directive({ selector: 'p-dialog' })
export class ReturnFocus {
    constructor() {
        const document = inject(DOCUMENT);
        const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
        const opener = document.activeElement as HTMLElement | null;

        inject(DestroyRef).onDestroy(() =>
            // Después de redibujar: el control puede haber estado deshabilitado mientras tanto.
            setTimeout(() => {
                const active = document.activeElement;

                if (opener?.isConnected && (!active || active === document.body || host.contains(active))) {
                    opener.focus();
                }
            })
        );
    }
}

/** Diálogo de la librería con la devolución del foco. */
export const APP_DIALOG = [DialogModule, ReturnFocus] as const;
