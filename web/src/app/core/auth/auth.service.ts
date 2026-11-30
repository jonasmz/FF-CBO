import { HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, switchMap, tap, throwError } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { ApiError } from '@/app/core/api/api-error';
import { SILENT_ERRORS } from '@/app/core/api/error.interceptor';
import { SessionTokens, SessionUser } from './session';
import { SessionStore } from './session-store';

@Injectable({ providedIn: 'root' })
export class AuthService {
    private readonly api = inject(ApiClient);
    private readonly session = inject(SessionStore);

    /** El fallo lo muestra el formulario. */
    login(email: string, password: string): Observable<SessionUser> {
        return this.api.post<SessionTokens>('/auth/login', { email, password }, silently()).pipe(
            tap((tokens) => this.session.setTokens(tokens)),
            switchMap(() =>
                this.loadUser(silently()).pipe(
                    catchError((error: unknown) => {
                        this.session.clear();

                        return throwError(() => error);
                    })
                )
            )
        );
    }

    /**
     * Recupera la sesión guardada al abrir la aplicación. Nunca falla: un 401 la descarta y cualquier
     * otro error la conserva (RU-01-05).
     */
    restore(): Observable<void> {
        const refreshToken = this.session.refreshToken;

        if (!refreshToken) {
            return of(undefined);
        }

        return this.api.post<SessionTokens>('/auth/refresh', { refreshToken }).pipe(
            tap((tokens) => this.session.setTokens(tokens)),
            switchMap(() => this.loadUser()),
            map(() => undefined),
            catchError((error: unknown) => {
                if (error instanceof ApiError && error.status === 401) {
                    this.session.clear();
                }

                return of(undefined);
            })
        );
    }

    /** Revoca la sesión en la API y borra la local aunque falle (RU-01-06). */
    logout(): Observable<void> {
        const refreshToken = this.session.refreshToken;
        const revoke = refreshToken ? this.api.post('/auth/logout', { refreshToken }, silently()) : of(null);

        return revoke.pipe(
            catchError(() => of(null)),
            map(() => this.session.clear())
        );
    }

    private loadUser(context?: HttpContext): Observable<SessionUser> {
        return this.api.get<SessionUser>('/auth/me', {}, context).pipe(tap((user) => this.session.setUser(user)));
    }
}

function silently(): HttpContext {
    return new HttpContext().set(SILENT_ERRORS, true);
}
