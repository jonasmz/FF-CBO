import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { toApiError } from './api-error';

describe('toApiError', () => {
    it('conserva el detalle, el código y los errores de campo de la API', () => {
        const error = toApiError(
            new HttpErrorResponse({
                status: 400,
                error: { code: 'common.validation_failed', detail: 'Uno o más datos no son válidos.', errors: { name: ['El nombre es obligatorio.'] } }
            })
        );

        expect(error).toMatchObject({ code: 'common.validation_failed', message: 'Uno o más datos no son válidos.', fieldErrors: { name: ['El nombre es obligatorio.'] } });
    });

    it('reconoce el conflicto de edición', () => {
        expect(toApiError(new HttpErrorResponse({ status: 409, error: { code: 'catalog.category.modified' } })).isModifiedConflict).toBe(true);
    });

    it('oculta el detalle de un 500 y muestra el identificador', () => {
        const error = toApiError(new HttpErrorResponse({ status: 500, error: { detail: 'interno', correlationId: 'abc123' } }));

        expect(error.message).toBe('Ocurrió un error inesperado. Código de referencia: abc123.');
    });

    it('indica la espera de un 429', () => {
        const error = toApiError(new HttpErrorResponse({ status: 429, headers: new HttpHeaders({ 'Retry-After': '30' }) }));

        expect(error.retryAfterSeconds).toBe(30);
        expect(error.message).toContain('30 segundos');
    });

    it('distingue el error de red', () => {
        expect(toApiError(new HttpErrorResponse({ status: 0 })).code).toBe('client.network');
    });
});
