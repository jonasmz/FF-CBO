import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { AuthService } from '@/app/core/auth/auth.service';
import { Notifier } from '@/app/core/notifications/notifier';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { AuthCard } from '../auth-card';
import { newPasswordControls } from '../password/new-password';
import { NewPasswordFields } from '../password/new-password-fields';

const INVALID_LINK = 'El enlace no es válido o venció. Pida uno nuevo.';

@Component({
    selector: 'app-reset-password',
    imports: [ReactiveFormsModule, RouterModule, ButtonModule, MessageModule, AuthCard, NewPasswordFields],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-auth-card subtitle="Defina una contraseña nueva">
        @if (invalidLink(); as message) {
            <div class="flex flex-col gap-6">
                <p-message severity="error" role="alert">{{ message }}</p-message>
                <p-button [attr.tabindex]="-1" label="Pedir un enlace nuevo" routerLink="/auth/forgot-password" styleClass="w-full" />
            </div>
        } @else {
            <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
                @if (failure(); as message) {
                    <p-message severity="error" role="alert">{{ message }}</p-message>
                }

                <app-new-password-fields [newPassword]="form.controls.newPassword" [repeatPassword]="form.controls.repeatPassword" />

                <p-button type="submit" label="Guardar contraseña" styleClass="w-full" [loading]="submitting()" [disabled]="submitting()" />
            </form>
        }

        <div class="text-center mt-6">
            <a routerLink="/auth/login" class="text-primary font-medium">Volver al inicio de sesión</a>
        </div>
    </app-auth-card>`
})
export class ResetPassword {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly notifier = inject(Notifier);

    private readonly email: string;
    private readonly token: string;

    protected readonly form = new FormGroup(newPasswordControls());
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);
    protected readonly invalidLink = signal<string | null>(null);

    constructor() {
        const query = inject(ActivatedRoute).snapshot.queryParamMap;

        this.email = query.get('email') ?? '';
        this.token = query.get('token') ?? '';

        // El token no queda en la barra de direcciones ni en el historial (RU-01-12).
        inject(Location).replaceState('/auth/reset-password');

        if (!this.email || !this.token) {
            this.invalidLink.set(INVALID_LINK);
        }
    }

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

        this.auth.resetPassword(this.email, this.token, this.form.getRawValue().newPassword).subscribe({
            next: () => {
                this.notifier.success('Contraseña guardada', 'Ya puede iniciar sesión con la contraseña nueva.');
                this.router.navigateByUrl('/auth/login');
            },
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        if (error.code === 'identity.invalid_reset_token') {
            this.invalidLink.set(error.message);
        } else if (error.code === 'identity.weak_password') {
            this.form.controls.newPassword.setErrors({ server: error.message });
            this.form.controls.newPassword.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            // Los errores de `email` o `token` no tienen campo: se muestran arriba.
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
