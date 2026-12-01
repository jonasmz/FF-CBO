import { ChangeDetectionStrategy, Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectModule } from '@openng/optimus-ui/select';
import { ApiError } from '@/app/core/api/api-error';
import { ROLE_NAMES, Role } from '@/app/core/auth/session';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { UserAccount, UsersApi } from './users-api';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Alta y edición de un usuario. Se crea cada vez que se abre. */
@Component({
    selector: 'app-user-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, InputTextModule, MessageModule, SelectModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog
        [header]="user() ? 'Editar usuario' : 'Nuevo usuario'"
        [visible]="true"
        (visibleChange)="closed.emit()"
        [modal]="true"
        [draggable]="false"
        [closable]="!submitting()"
        [closeOnEscape]="!submitting()"
        [style]="{ width: 'min(28rem, 95vw)' }"
    >
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <label for="userEmail" class="block font-medium mb-2">Correo</label>
                <input pInputText id="userEmail" type="email" autocomplete="off" formControlName="email" class="w-full" />
                <app-field-error [control]="form.controls.email" />
            </div>

            <div>
                <label for="userRole" class="block font-medium mb-2">Rol</label>
                <p-select inputId="userRole" formControlName="role" [options]="roles" placeholder="Elija un rol" appendTo="body" [fluid]="true" />
                <app-field-error [control]="form.controls.role" />
            </div>

            @if (!user()) {
                <small class="text-muted-color">Recibirá por correo un enlace para definir su contraseña, válido durante 1 hora. Si vence, puede pedir otro desde "¿Olvidó su contraseña?".</small>
            }

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" [label]="user() ? 'Guardar' : 'Crear usuario'" [loading]="submitting()" [disabled]="submitting()" />
            </div>
        </form>
    </p-dialog>`
})
export class UserDialog implements OnInit {
    private readonly users = inject(UsersApi);

    /** `null` para un alta. */
    readonly user = input<UserAccount | null>(null);

    readonly saved = output<UserAccount>();

    /** El listado quedó desactualizado o no se sabe si la operación se aplicó: hay que releerlo (RU-G-05, RU-G-06). */
    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly roles = Object.entries(ROLE_NAMES).map(([value, label]) => ({ value, label }));
    protected readonly form = new FormGroup({
        email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email, Validators.maxLength(320)] }),
        role: new FormControl<Role | null>(null, Validators.required)
    });
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    ngOnInit(): void {
        const user = this.user();

        if (user) {
            this.form.setValue({ email: user.email, role: user.role });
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

        const { email, role } = this.form.getRawValue();
        const user = this.user();
        const request = user ? this.users.update(user.id, { email, role: role!, version: user.version }) : this.users.create(email, role!);

        request.subscribe({
            next: (result) => this.saved.emit(result),
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        // El aviso de estos dos casos ya lo mostró el interceptor.
        if (error.isModifiedConflict || error.isUnavailable) {
            this.outdated.emit();
        } else if (error.code === 'identity.email_in_use' || error.code === 'identity.invalid_email') {
            this.form.controls.email.setErrors({ server: error.message });
            this.form.controls.email.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
