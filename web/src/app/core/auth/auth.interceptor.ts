import { HttpContextToken, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, of, switchMap, throwError } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { SessionStore } from './session-store';
import { TokenRefresher } from './token-refresher';

/** Para las solicitudes que no deben renovar la sesión. */
export const SKIP_REFRESH = new HttpContextToken<boolean>(() => false);

// Las anónimas tampoco: una sesión vencida no debe impedirlas.
const WITHOUT_REFRESH = ['/api/v1/auth/login', '/api/v1/auth/refresh', '/api/v1/auth/forgot-password', '/api/v1/auth/reset-password'];

/**
 * Envía el access token en las solicitudes a la API. Lo renueva si está por vencer y, ante un 401,
 * renueva y repite la solicitud una sola vez (RU-01-03).
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
    const session = inject(SessionStore);
    const refresher = inject(TokenRefresher);

    if (!request.url.startsWith('/api/')) {
        return next(request);
    }

    if (request.context.get(SKIP_REFRESH) || WITHOUT_REFRESH.includes(request.url)) {
        return next(authorize(request, session.accessToken));
    }

    return refresher.ensureFresh().pipe(
        switchMap(() => {
            const token = session.accessToken;

            return next(authorize(request, token)).pipe(
                catchError((error: unknown) => {
                    if (!(error instanceof ApiError) || error.status !== 401 || !session.refreshToken) {
                        return throwError(() => error);
                    }

                    // Si el token ya cambió, otra solicitud renovó: basta con repetir.
                    const renewed = session.accessToken === token ? refresher.refresh() : of(undefined);

                    return renewed.pipe(switchMap(() => next(authorize(request, session.accessToken))));
                })
            );
        })
    );
};

function authorize(request: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
    return token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
}
