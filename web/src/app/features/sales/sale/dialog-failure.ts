import { FormGroup } from '@angular/forms';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { OUTDATED_CODES } from './sale-store';

/**
 * Fallo al guardar desde un diálogo de la venta. Devuelve `true` si el diálogo debe cerrarse porque la venta se
 * releyó y hay que volver a partir de ella (RU-G-05, RU-G-06); si no, deja el motivo en el formulario o en `show`.
 */
export function handleSaveFailure(error: ApiError, form: FormGroup, notifier: Notifier, show: (message: string | null) => void, summary = 'No se guardaron los cambios'): boolean {
    if (error.isUnavailable || OUTDATED_CODES.includes(error.code)) {
        // La falta de respuesta y el cambio de versión ya los avisó el interceptor.
        if (!error.isUnavailable && !error.isModifiedConflict) {
            notifier.warn(summary, error.message);
        }

        return true;
    }

    show(Object.keys(error.fieldErrors).length > 0 ? applyFieldErrors(form, error).join(' ') || null : error.message);

    return false;
}
