import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { AuthService } from '@/app/core/auth/auth.service';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { AuthCard } from '../auth-card';

@Component({
    selector: 'app-forgot-password',
    imports: [ReactiveFormsModule, RouterModule, ButtonModule, InputTextModule, MessageModule, FieldError, AuthCard],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-auth-card subtitle="Recupere su contraseña">
        @if (sent()) {
            <p-message severity="success" role="status">Si el correo corresponde a una cuenta activa, recibirá un enlace para definir una contraseña nueva.</p-message>
            <p class="text-center text-muted-color mt-4 mb-0">Si tiene problemas para recibir los correos de restablecimiento, contacte con un administrador del sistema.</p>
        } @else {
            <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
                @if (failure(); as message) {
                    <p-message severity="error" role="alert">{{ message }}</p-message>
                }

                <div>
                    <label for="email" class="block font-medium mb-2">Correo</label>
                    <input pInputText id="email" type="email" autocomplete="username" formControlName="email" class="w-full" />
                    <app-field-error [control]="form.controls.email" />
                </div>

                <p-button type="submit" label="Enviar enlace" styleClass="w-full" [loading]="submitting()" [disabled]="submitting()" />
            </form>
        }

        <div class="text-center mt-6">
            <a routerLink="/auth/login" class="text-primary font-medium">Volver al inicio de sesión</a>
        </div>
    </app-auth-card>`
})
export class ForgotPassword {
    private readonly auth = inject(AuthService);

    protected readonly form = inject(FormBuilder).nonNullable.group({
        email: ['', [Validators.required, Validators.email]]
    });
    protected readonly submitting = signal(false);
    protected readonly sent = signal(false);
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

        this.auth.forgotPassword(this.form.getRawValue().email).subscribe({
            next: () => this.sent.set(true),
            error: (error: ApiError) => {
                this.submitting.set(false);

                const hasFields = Object.keys(error.fieldErrors).length > 0;
                this.failure.set(hasFields ? applyFieldErrors(this.form, error).join(' ') || null : error.message);
            }
        });
    }
}
