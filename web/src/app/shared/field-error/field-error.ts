import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { map, startWith, switchMap } from 'rxjs';

/** Mensaje de error de un campo, de la validación local o de la API (RU-G-08). */
@Component({
    selector: 'app-field-error',
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `@if (message(); as text) {
        <small class="block mt-1 text-red-700 dark:text-red-400" role="alert">{{ text }}</small>
    }`
})
export class FieldError {
    readonly control = input.required<AbstractControl>();

    // Cada cambio del control produce un valor distinto, que recalcula el mensaje.
    private readonly changes = toSignal(
        toObservable(this.control).pipe(
            switchMap((control) => control.events.pipe(startWith(null))),
            map(() => ({}))
        )
    );

    protected readonly message = computed(() => {
        this.changes();
        const { errors, touched } = this.control();

        return errors && touched ? describe(errors) : null;
    });
}

function describe(errors: ValidationErrors): string {
    if (errors['server']) return errors['server'];
    if (errors['required']) return 'El dato es obligatorio.';
    if (errors['email']) return 'El correo no es válido.';
    if (errors['minlength']) return `Debe tener al menos ${errors['minlength'].requiredLength} caracteres.`;
    if (errors['maxlength']) return `Admite hasta ${errors['maxlength'].requiredLength} caracteres.`;
    if (errors['min']) return `El valor mínimo es ${errors['min'].min}.`;
    if (errors['max']) return `El valor máximo es ${errors['max'].max}.`;
    if (errors['passwordPolicy']) return 'La contraseña no cumple la política.';
    if (errors['passwordMismatch']) return 'Las contraseñas no coinciden.';

    return 'El dato no es válido.';
}
