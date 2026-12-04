import { Injectable, signal } from '@angular/core';
import { CODE_PAGE_PC858 } from './escpos';

const KEY = 'buena-onda.printer';

interface StoredSettings {
    openDrawer: boolean;
    codePage: number;
}

/** Opciones de impresión de esta PC y este navegador (RU-10-03); se guardan en `localStorage`. */
@Injectable({ providedIn: 'root' })
export class PrinterSettings {
    /** Abrir el cajón al imprimir un ticket con cobros que afectan la caja (RU-10-06). */
    readonly openDrawer = signal(true);

    /** Número de la página de códigos PC858 en este firmware (`ESC t n`). */
    readonly codePage = signal(CODE_PAGE_PC858);

    constructor() {
        try {
            const stored = JSON.parse(localStorage.getItem(KEY) ?? '{}') as Partial<StoredSettings>;

            if (typeof stored.openDrawer === 'boolean') {
                this.openDrawer.set(stored.openDrawer);
            }

            if (Number.isInteger(stored.codePage) && stored.codePage! >= 0 && stored.codePage! <= 255) {
                this.codePage.set(stored.codePage!);
            }
        } catch {
            // Un valor dañado se ignora: quedan los iniciales.
        }
    }

    save(settings: StoredSettings): void {
        this.openDrawer.set(settings.openDrawer);
        this.codePage.set(settings.codePage);
        localStorage.setItem(KEY, JSON.stringify(settings));
    }
}
