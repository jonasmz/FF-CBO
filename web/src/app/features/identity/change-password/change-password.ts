import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { PasswordModule } from '@openng/optimus-ui/password';
import { ApiError } from '@/app/core/api/api-error';
import { AuthService } from '@/app/core/auth/auth.service';
import { Notifier } from '@/app/core/notifications/notifier';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { newPasswordControls } from '../password/new-password';
import { NewPasswordFields } from '../password/new-password-fields';

@Component({
    selector: 'app-change-password',
    imports: [ReactiveFormsModule, ButtonModule, MessageModule, PasswordModule, FieldError, NewPasswordFields],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-136">
        <h1 class="text-2xl!">Mi contraseña</h1>
        <p class="text-muted-color mb-6!">Al cambiarla se cierran todas sus sesiones y deberá iniciar sesión nuevamente.</p>

        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <label for="currentPassword" class="block font-medium mb-2">Contraseña actual</label>
                <p-password inputId="currentPassword" autocomplete="current-password" formControlName="currentPassword" [toggleMask]="true" [feedback]="false" [fluid]="true" />
                <app-field-error [control]="form.controls.currentPassword" />
            </div>

            <app-new-password-fields [newPassword]="form.controls.newPassword" [repeatPassword]="form.controls.repeatPassword" />

            <p-button type="submit" label="Cambiar contraseña" [loading]="submitting()" [disabled]="submitting()" />
        </form>
    </div>`
})
export class ChangePassword {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly notifier = inject(Notifier);

    protected readonly form = new FormGroup({
        currentPassword: new FormControl('', { nonNullable: true, validators: Validators.required }),
        ...newPasswordControls()
    });
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    protected submit(): void {
        if (this.submitting()) {
            return;
        }

        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        this.submitting.set(true);
        this.failure.set(null);

        const { currentPassword, newPassword } = this.form.getRawValue();

        this.auth.changePassword(currentPassword, newPassword).subscribe({
            next: () => {
                this.notifier.success('Contraseña cambiada', 'La sesión se cerró. Inicie sesión con la contraseña nueva.');
                this.router.navigateByUrl('/auth/login');
            },
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        const field = { 'identity.wrong_current_password': this.form.controls.currentPassword, 'identity.weak_password': this.form.controls.newPassword }[error.code];

        if (field) {
            field.setErrors({ server: error.message });
            field.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
