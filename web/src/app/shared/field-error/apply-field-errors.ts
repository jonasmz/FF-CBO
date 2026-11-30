import { AbstractControl } from '@angular/forms';
import { ApiError } from '@/app/core/api/api-error';

/**
 * Asigna a cada control su error de validación de la API. Devuelve los mensajes sin control en el
 * formulario, para mostrarlos aparte.
 */
export function applyFieldErrors(form: AbstractControl, error: ApiError): string[] {
    const unmatched: string[] = [];

    for (const [field, messages] of Object.entries(error.fieldErrors)) {
        // La API nombra las listas como `lines[0].quantity`; los formularios, como `lines.0.quantity`.
        const control = form.get(field.replace(/\[(\d+)\]/g, '.$1'));

        if (control) {
            control.setErrors({ server: messages.join(' ') });
            control.markAsTouched();
        } else {
            unmatched.push(...messages);
        }
    }

    return unmatched;
}
