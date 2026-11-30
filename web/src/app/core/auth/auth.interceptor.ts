import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { SessionStore } from './session-store';

/** Envía el access token en las solicitudes a la API. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
    const token = inject(SessionStore).accessToken;

    if (!token || !request.url.startsWith('/api/')) {
        return next(request);
    }

    return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
