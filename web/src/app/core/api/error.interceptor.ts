import { HttpContextToken, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { Notifier } from '@/app/core/notifications/notifier';
import { ApiError, toApiError } from './api-error';

/** Para las consultas de fondo, cuyo fallo muestra la propia pantalla. */
export const SILENT_ERRORS = new HttpContextToken<boolean>(() => false);

/**
 * Convierte los errores en `ApiError` y avisa los que no dependen de la pantalla. Los demás
 * (validación, reglas de negocio y fallos de lectura) los muestra quien hizo la solicitud.
 */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
    const notifier = inject(Notifier);

    return next(request).pipe(
        catchError((failure: unknown) => {
            if (!(failure instanceof HttpErrorResponse)) {
                return throwError(() => failure);
            }

            const error = toApiError(failure);

            if (!request.context.get(SILENT_ERRORS)) {
                notify(notifier, error, request.method);
            }

            return throwError(() => error);
        })
    );
};

function notify(notifier: Notifier, error: ApiError, method: string): void {
    if (error.status === 403) {
        notifier.warn('Sin permiso', 'Su usuario no tiene permiso para esta operación.');
    } else if (error.status === 429) {
        notifier.warn('Demasiadas solicitudes', error.message);
    } else if (error.isModifiedConflict) {
        notifier.warn('Los datos cambiaron', error.message);
    } else if (error.isUnavailable && method !== 'GET') {
        notifier.error('No se pudo completar la operación', error.message);
    }
}
