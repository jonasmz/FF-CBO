import { HttpContextToken, HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, mergeMap, throwError } from 'rxjs';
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

            // En las descargas el cuerpo del error llega como Blob: se lee para conservar el código.
            return from(readBlobError(failure)).pipe(mergeMap((response) => fail(response, request, notifier)));
        })
    );
};

function fail(failure: HttpErrorResponse, request: HttpRequest<unknown>, notifier: Notifier) {
    const error = toApiError(failure);

    if (!request.context.get(SILENT_ERRORS)) {
        notify(notifier, error, request.method);
    }

    return throwError(() => error);
}

async function readBlobError(failure: HttpErrorResponse): Promise<HttpErrorResponse> {
    if (!(failure.error instanceof Blob)) {
        return failure;
    }

    try {
        const body: unknown = JSON.parse(await failure.error.text());

        return new HttpErrorResponse({ error: body, headers: failure.headers, status: failure.status, statusText: failure.statusText, url: failure.url ?? undefined });
    } catch {
        return new HttpErrorResponse({ headers: failure.headers, status: failure.status, statusText: failure.statusText, url: failure.url ?? undefined });
    }
}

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
