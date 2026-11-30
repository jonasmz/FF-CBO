import { HttpErrorResponse } from '@angular/common/http';

/** Cuerpo `ProblemDetails` de la API. */
interface ProblemDetails {
    code?: string;
    detail?: string;
    correlationId?: string;
    errors?: Record<string, string[]>;
}

/**
 * Error de la API listo para mostrar. `message` es el texto para el usuario; las decisiones del código
 * se toman por `code` o `status` (RU-G-07).
 */
export class ApiError extends Error {
    override readonly name = 'ApiError';

    constructor(
        readonly status: number,
        readonly code: string,
        message: string,
        readonly correlationId?: string,
        /** Errores de validación por campo, en `camelCase`. */
        readonly fieldErrors: Record<string, string[]> = {},
        readonly retryAfterSeconds?: number
    ) {
        super(message);
    }

    /** Otra persona cambió el recurso: hay que recargarlo sin sobrescribir (RU-G-06). */
    get isModifiedConflict(): boolean {
        // `identity.user_modified` es el único código que no termina en `.modified`.
        return this.status === 409 && /[._]modified$/.test(this.code);
    }

    /** Sin respuesta de la API o fallo del servidor: no se sabe si la operación se aplicó. */
    get isUnavailable(): boolean {
        return this.status === 0 || this.status >= 500;
    }
}

export function toApiError(response: HttpErrorResponse): ApiError {
    const { status } = response;
    const problem: ProblemDetails = typeof response.error === 'object' && response.error !== null ? response.error : {};

    // 502 y 504 los responde el proxy cuando no llega a la API.
    if (status === 0 || status === 502 || status === 504) {
        return new ApiError(status, 'client.network', 'No se pudo conectar con el servidor. Revise la conexión e intente nuevamente.');
    }

    const correlationId = problem.correlationId ?? response.headers.get('X-Correlation-ID') ?? undefined;

    if (status === 429) {
        const seconds = Number(response.headers.get('Retry-After')) || undefined;
        const wait = seconds ? `${seconds} ${seconds === 1 ? 'segundo' : 'segundos'}` : 'un momento';

        return new ApiError(status, problem.code ?? 'common.too_many_requests', `Demasiadas solicitudes. Espere ${wait} antes de reintentar.`, correlationId, {}, seconds);
    }

    if (status >= 500) {
        const reference = correlationId ? ` Código de referencia: ${correlationId}.` : '';

        return new ApiError(status, problem.code ?? 'common.unexpected_error', `Ocurrió un error inesperado.${reference}`, correlationId);
    }

    return new ApiError(status, problem.code ?? 'common.request_error', problem.detail ?? 'No se pudo completar la solicitud.', correlationId, problem.errors ?? {});
}
