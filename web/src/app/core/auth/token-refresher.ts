import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, finalize, firstValueFrom, from, of, shareReplay } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { ApiError } from '@/app/core/api/api-error';
import { loginTree } from './return-url';
import { SessionTokens } from './session';
import { SessionStore } from './session-store';

const LOCK_NAME = 'buena-onda.session';
const RENEW_AHEAD_MS = 30_000;

/** Renueva la sesión con una sola solicitud en curso, también entre pestañas (RU-01-02). */
@Injectable({ providedIn: 'root' })
export class TokenRefresher {
    private readonly api = inject(ApiClient);
    private readonly session = inject(SessionStore);
    private readonly router = inject(Router);

    private inFlight: Observable<void> | null = null;

    /** Espera la renovación en curso o renueva si el access token está por vencer (RU-01-04). */
    ensureFresh(): Observable<void> {
        if (this.inFlight) {
            return this.inFlight;
        }

        return this.session.refreshToken && this.session.accessTokenExpiresWithin(RENEW_AHEAD_MS) ? this.refresh() : of(undefined);
    }

    refresh(): Observable<void> {
        this.inFlight ??= from(this.exclusive(() => this.renew())).pipe(
            finalize(() => (this.inFlight = null)),
            shareReplay({ bufferSize: 1, refCount: false })
        );

        return this.inFlight;
    }

    /** Ejecuta la tarea sin que otra pestaña cambie el refresh token. Requiere contexto seguro. */
    exclusive<T>(task: () => Promise<T>): Promise<T> {
        // `navigator.locks` no existe sin HTTPS ni `localhost`.
        return navigator.locks ? (navigator.locks.request(LOCK_NAME, task) as Promise<T>) : task();
    }

    private async renew(): Promise<void> {
        // Se lee dentro del bloqueo: otra pestaña pudo rotarlo mientras se esperaba.
        const refreshToken = this.session.refreshToken;

        if (!refreshToken) {
            this.expire();
            throw new ApiError(401, 'identity.invalid_refresh_token', 'La sesión terminó. Inicie sesión nuevamente.');
        }

        try {
            this.session.setTokens(await firstValueFrom(this.api.post<SessionTokens>('/auth/refresh', { refreshToken })));
        } catch (error) {
            // Un error de red, 429 o 5xx conserva la sesión (RU-01-05).
            if (error instanceof ApiError && error.status === 401) {
                this.expire();
            }

            throw error;
        }
    }

    /** Al abrir la aplicación todavía no hay usuario y de la ruta se ocupa la guarda. */
    private expire(): void {
        const active = this.session.user() !== null;

        this.session.clear();

        if (active) {
            this.router.navigateByUrl(loginTree(this.router, this.router.url));
        }
    }
}
