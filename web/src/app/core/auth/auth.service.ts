import { HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { Observable, catchError, filter, finalize, firstValueFrom, from, fromEvent, map, of, shareReplay, switchMap, tap, throwError } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { ApiError } from '@/app/core/api/api-error';
import { SILENT_ERRORS } from '@/app/core/api/error.interceptor';
import { AppSettings } from '@/app/core/settings/app-settings';
import { SKIP_REFRESH } from './auth.interceptor';
import { loginTree, safeReturnUrl } from './return-url';
import { SessionTokens, SessionUser } from './session';
import { REFRESH_TOKEN_KEY, SessionStore } from './session-store';
import { TokenRefresher } from './token-refresher';

@Injectable({ providedIn: 'root' })
export class AuthService {
    private readonly api = inject(ApiClient);
    private readonly session = inject(SessionStore);
    private readonly refresher = inject(TokenRefresher);
    private readonly router = inject(Router);
    private readonly settings = inject(AppSettings);

    private restoring: Observable<void> | null = null;

    constructor() {
        // El evento solo llega por cambios hechos en otras pestañas. `key` es `null` al vaciar todo.
        fromEvent<StorageEvent>(window, 'storage')
            .pipe(
                filter((event) => event.key === REFRESH_TOKEN_KEY || event.key === null),
                takeUntilDestroyed()
            )
            .subscribe((event) => this.followOtherTab(event));
    }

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
     * Recupera la sesión guardada. Nunca falla: un 401 la descarta y cualquier otro error la conserva
     * (RU-01-05). Las llamadas simultáneas comparten las solicitudes (RU-01-14).
     */
    restore(): Observable<void> {
        if (!this.session.refreshToken) {
            return of(undefined);
        }

        this.restoring ??= this.refresher.refresh().pipe(
            switchMap(() => this.loadUser()),
            map(() => undefined),
            catchError(() => of(undefined)),
            finalize(() => (this.restoring = null)),
            shareReplay({ bufferSize: 1, refCount: false })
        );

        return this.restoring;
    }

    /** Revoca la sesión en la API y borra la local aunque falle (RU-01-06). */
    logout(): Observable<void> {
        return this.refresher.ensureFresh().pipe(
            catchError(() => of(undefined)),
            switchMap(() => this.refresher.exclusive(() => firstValueFrom(this.revoke())))
        );
    }

    private revoke(): Observable<void> {
        const refreshToken = this.session.refreshToken;
        // No renueva: el bloqueo de la sesión ya está tomado.
        const request = refreshToken ? this.api.post('/auth/logout', { refreshToken }, silently().set(SKIP_REFRESH, true)) : of(null);

        return request.pipe(
            catchError(() => of(null)),
            map(() => this.session.clear())
        );
    }

    /** El fallo lo muestra el formulario. La API responde igual exista o no la cuenta (RU-01-10). */
    forgotPassword(email: string): Observable<void> {
        return this.api.post<void>('/auth/forgot-password', { email }, silently());
    }

    /** El fallo lo muestra el formulario. */
    resetPassword(email: string, token: string, newPassword: string): Observable<void> {
        return this.api.post<void>('/auth/reset-password', { email, token, newPassword }, silently());
    }

    /** La API cierra todas las sesiones: se borra también la local (RU-01-13). El fallo lo muestra el formulario. */
    changePassword(currentPassword: string, newPassword: string): Observable<void> {
        return this.api.post('/auth/change-password', { currentPassword, newPassword }, silently()).pipe(switchMap(() => this.endSession()));
    }

    /** Borra solo la sesión local, cuando la API ya revocó la de la cuenta. */
    endSession(): Observable<void> {
        return from(this.refresher.exclusive(async () => this.session.clear()));
    }

    /** Refleja el inicio o cierre de sesión hecho en otra pestaña (RU-01-07). */
    private followOtherTab(event: StorageEvent): void {
        if (!this.session.refreshToken) {
            if (this.session.user()) {
                this.session.clear();
                this.router.navigateByUrl(loginTree(this.router, this.router.url));
            }

            return;
        }

        // Un cambio de un token a otro es una renovación.
        if (event.oldValue !== null) {
            return;
        }

        this.restore().subscribe(() => {
            if (this.session.user() && this.router.url.startsWith('/auth/login')) {
                this.router.navigateByUrl(safeReturnUrl(this.router.parseUrl(this.router.url).queryParams['returnUrl']));
            }
        });
    }

    /** La sesión se da por iniciada con los ajustes ya leídos, porque las pantallas los necesitan (RU-02-01). */
    private loadUser(context?: HttpContext): Observable<SessionUser> {
        return this.api.get<SessionUser>('/auth/me', {}, context).pipe(
            switchMap((user) => this.settings.load(context).pipe(map(() => user))),
            tap((user) => this.session.setUser(user))
        );
    }
}

function silently(): HttpContext {
    return new HttpContext().set(SILENT_ERRORS, true);
}
