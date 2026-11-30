import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { PasswordModule } from '@openng/optimus-ui/password';
import { FieldError } from '@/app/shared/field-error/field-error';

/** Campos de la contraseña nueva, con la política a la vista (RU-01-11). */
@Component({
    selector: 'app-new-password-fields',
    imports: [ReactiveFormsModule, PasswordModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'flex flex-col gap-6' },
    template: `<div>
            <label for="newPassword" class="block font-medium mb-2">Contraseña nueva</label>
            <p-password inputId="newPassword" autocomplete="new-password" [formControl]="newPassword()" [toggleMask]="true" [feedback]="false" [fluid]="true" />
            <small class="block mt-1 text-muted-color">Al menos 10 caracteres, con mayúscula, minúscula y número.</small>
            <app-field-error [control]="newPassword()" />
        </div>

        <div>
            <label for="repeatPassword" class="block font-medium mb-2">Repetir la contraseña nueva</label>
            <p-password inputId="repeatPassword" autocomplete="new-password" [formControl]="repeatPassword()" [toggleMask]="true" [feedback]="false" [fluid]="true" />
            <app-field-error [control]="repeatPassword()" />
        </div>`
})
export class NewPasswordFields {
    readonly newPassword = input.required<FormControl<string>>();

    readonly repeatPassword = input.required<FormControl<string>>();
}
