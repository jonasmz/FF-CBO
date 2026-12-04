import { HttpContext } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';

/** Configuración del restaurante, como la devuelve `/settings`. */
export interface RestaurantSettings {
    name: string;
    address: string | null;
    phone: string | null;
    email: string | null;
    currencyCode: string;
    /** Si las anulaciones, cortesías y reintegros esperan la aprobación de un ADMIN. */
    requiresReversalApproval: boolean;
    /** Identificador IANA; solo lectura. */
    timeZone: string;
    createdAt: string;
    updatedAt: string;
    version: string;
}

/**
 * Ajustes del restaurante que usa la interfaz. Se leen al iniciar sesión (RU-02-01), antes de mostrar
 * las pantallas; hasta entonces valen los iniciales.
 */
@Injectable({ providedIn: 'root' })
export class AppSettings {
    private readonly api = inject(ApiClient);

    readonly name = signal('Buena Onda');

    readonly currency = signal('ARS');

    readonly address = signal<string | null>(null);

    readonly phone = signal<string | null>(null);

    readonly timeZone = signal('America/Argentina/Buenos_Aires');

    /** Sin aprobación, las anulaciones, cortesías y reintegros se confirman al crearlos. */
    readonly requiresReversalApproval = signal(true);

    /** Lee la configuración y la aplica. */
    load(context?: HttpContext): Observable<RestaurantSettings> {
        return this.api.get<RestaurantSettings>('/settings', {}, context).pipe(tap((settings) => this.apply(settings)));
    }

    apply(settings: RestaurantSettings): void {
        this.name.set(settings.name);
        this.currency.set(settings.currencyCode);
        this.address.set(settings.address);
        this.phone.set(settings.phone);
        this.timeZone.set(settings.timeZone);
        this.requiresReversalApproval.set(settings.requiresReversalApproval);
    }
}
