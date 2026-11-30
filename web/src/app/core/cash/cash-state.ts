import { HttpContext } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { EMPTY, Observable, Subject, catchError, filter, fromEvent, map, merge, of, startWith, switchMap } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { ApiError } from '@/app/core/api/api-error';
import { SILENT_ERRORS } from '@/app/core/api/error.interceptor';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashSession } from './cash-session';

interface Reading {
    session: CashSession | null | undefined;
    error: ApiError | null;
}

/**
 * Estado de la caja, compartido por las pantallas que operan con ella. Se relee al navegar y al volver a la
 * pestaña (RU-04-02); gana siempre la última lectura pedida.
 */
@Injectable({ providedIn: 'root' })
export class CashState {
    private readonly api = inject(ApiClient);
    private readonly user = inject(SessionStore).user;
    private readonly requests = new Subject<void>();
    private readonly current = signal<CashSession | null | undefined>(undefined);
    private readonly failure = signal<ApiError | null>(null);

    /** La sesión abierta, `null` con la caja cerrada o `undefined` si todavía no se sabe. */
    readonly session = this.current.asReadonly();

    /** Fallo de la última lectura; en ese caso `session` es `undefined`. */
    readonly error = this.failure.asReadonly();

    constructor() {
        const navigations = inject(Router).events.pipe(filter((event) => event instanceof NavigationEnd));
        const returns = fromEvent(document, 'visibilitychange').pipe(filter(() => document.visibilityState === 'visible'));

        merge(navigations, returns, this.requests)
            .pipe(
                startWith(null),
                switchMap(() => this.read()),
                takeUntilDestroyed()
            )
            .subscribe(({ session, error }) => {
                this.current.set(session);
                this.failure.set(error);
            });
    }

    /** Relee sin ocultar lo que se está mostrando. */
    reload(): void {
        this.requests.next();
    }

    /** Descarta lo conocido y relee, cuando no se sabe si una operación se aplicó (RU-G-05). */
    reset(): void {
        this.current.set(undefined);
        this.failure.set(null);
        this.reload();
    }

    /** Aplica la sesión que devolvió una escritura. La relectura descarta las anteriores a ella. */
    apply(session: CashSession | null): void {
        this.current.set(session);
        this.failure.set(null);
        this.reload();
    }

    private read(): Observable<Reading> {
        if (!this.user()) {
            return EMPTY;
        }

        return this.api.get<CashSession>('/cash-sessions/current', {}, new HttpContext().set(SILENT_ERRORS, true)).pipe(
            map((session): Reading => ({ session, error: null })),
            // Con la caja cerrada la API responde 404, que no es un error (RU-04-01).
            catchError((error: ApiError) => of<Reading>(error.code === 'cash.no_open_session' ? { session: null, error: null } : { session: undefined, error }))
        );
    }
}
