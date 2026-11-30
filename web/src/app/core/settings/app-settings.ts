import { Injectable, signal } from '@angular/core';

/** Ajustes del restaurante que usa la interfaz. Valen estos hasta que F02 los lea de la API. */
@Injectable({ providedIn: 'root' })
export class AppSettings {
    readonly currency = signal('ARS');

    readonly timeZone = signal('America/Argentina/Buenos_Aires');
}
