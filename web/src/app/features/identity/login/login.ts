import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { PasswordModule } from '@openng/optimus-ui/password';
import { ApiError } from '@/app/core/api/api-error';
import { AuthService } from '@/app/core/auth/auth.service';
import { safeReturnUrl } from '@/app/core/auth/return-url';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';

@Component({
    selector: 'app-login',
    imports: [ReactiveFormsModule, ButtonModule, InputTextModule, MessageModule, PasswordModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<main class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen p-4">
        <div class="w-full max-w-136 rounded-[56px] p-[0.3rem]" style="background: linear-gradient(180deg, var(--primary-color) 10%, transparent 30%)">
            <div class="bg-surface-0 dark:bg-surface-900 rounded-[53px] py-16 px-8 sm:px-16">
                <div class="text-center mb-8">
                    <h1 class="text-3xl! mb-4!">Buena Onda</h1>
                    <p class="text-muted-color font-medium">Inicie sesión para continuar</p>
                </div>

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
            </div>
        </div>
    </main>`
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
