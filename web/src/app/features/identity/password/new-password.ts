import { FormControl, ValidatorFn, Validators } from '@angular/forms';

/** La misma política que exige la API (RU-01-11). */
const policy: ValidatorFn = ({ value }) => (!value || (value.length >= 10 && /[A-Z]/.test(value) && /[a-z]/.test(value) && /[0-9]/.test(value)) ? null : { passwordPolicy: true });

/** Contraseña nueva y su repetición, que debe coincidir. */
export function newPasswordControls() {
    const newPassword = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(256), policy] });
    const repeatPassword = new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, ({ value }) => (!value || value === newPassword.value ? null : { passwordMismatch: true })]
    });

    newPassword.valueChanges.subscribe(() => repeatPassword.updateValueAndValidity());

    return { newPassword, repeatPassword };
}
