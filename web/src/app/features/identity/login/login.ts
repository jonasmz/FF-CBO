import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { PasswordModule } from '@openng/optimus-ui/password';
import { ApiError } from '@/app/core/api/api-error';
import { AuthService } from '@/app/core/auth/auth.service';
import { safeReturnUrl } from '@/app/core/auth/return-url';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { AuthCard } from '../auth-card';

@Component({
    selector: 'app-login',
    imports: [ReactiveFormsModule, RouterModule, ButtonModule, InputTextModule, MessageModule, PasswordModule, FieldError, AuthCard],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-auth-card subtitle="Inicie sesión para continuar">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <label for="email" class="block font-medium mb-2">Correo</label>
                <input pInputText id="email" type="email" autocomplete="username" formControlName="email" class="w-full" />
                <app-field-error [control]="form.controls.email" />
            </div>

            <div>
                <label for="password" class="block font-medium mb-2">Contraseña</label>
                <p-password inputId="password" autocomplete="current-password" formControlName="password" [toggleMask]="true" [feedback]="false" [fluid]="true" />
                <app-field-error [control]="form.controls.password" />
            </div>

            <p-button type="submit" label="Ingresar" styleClass="w-full" [loading]="submitting()" [disabled]="submitting()" />
        </form>

        <div class="text-center mt-6">
            <a routerLink="/auth/forgot-password" class="text-primary font-medium">¿Olvidó su contraseña?</a>
        </div>
    </app-auth-card>`
})
export class Login {
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    protected readonly form = inject(FormBuilder).nonNullable.group({
        email: ['', [Validators.required, Validators.email]],
        password: ['', Validators.required]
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

        const { email, password } = this.form.getRawValue();

        this.auth.login(email, password).subscribe({
            next: () => this.router.navigateByUrl(safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'))),
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        if (Object.keys(error.fieldErrors).length === 0) {
            this.failure.set(error.message);
            return;
        }

        this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
    }
}
