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
import { NewEmployee, UserAccount, UsersApi } from './users-api';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

const LOWER = 'abcdefghijkmnopqrstuvwxyz';
const UPPER = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
const DIGITS = '23456789';
const PASSWORD_RULE = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{10,}$/;

/** Entero uniforme en [0, max) con aleatoriedad criptográfica. */
function randomBelow(max: number): number {
    const limit = Math.floor(0x100000000 / max) * max;
    const buffer = new Uint32Array(1);

    do {
        crypto.getRandomValues(buffer);
    } while (buffer[0] >= limit);

    return buffer[0] % max;
}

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

            <div>
                <label for="userPassword" class="block font-medium mb-2">{{ user() ? 'Contraseña nueva (opcional)' : 'Contraseña (opcional)' }}</label>
                <div class="flex gap-2">
                    <input pInputText id="userPassword" [type]="showPassword() ? 'text' : 'password'" autocomplete="new-password" formControlName="password" class="w-full" />
                    <p-button type="button" icon="pi pi-key" severity="secondary" [outlined]="true" ariaLabel="Generar contraseña aleatoria" title="Generar contraseña aleatoria" [disabled]="submitting()" (onClick)="generate()" />
                    <p-button type="button" [icon]="showPassword() ? 'pi pi-eye-slash' : 'pi pi-eye'" severity="secondary" [outlined]="true" [ariaLabel]="showPassword() ? 'Ocultar contraseña' : 'Mostrar contraseña'" (onClick)="showPassword.set(!showPassword())" />
                </div>
                <app-field-error [control]="form.controls.password" />
                <small class="text-muted-color block mt-2">
                    Al menos 10 caracteres, con mayúscula, minúscula y número.
                    @if (user()) {
                        Si la define, se cierran las sesiones del usuario; si la deja vacía, no cambia.
                    } @else {
                        Si la deja vacía, recibirá por correo un enlace para definirla, válido durante 1 hora.
                    }
                </small>
            </div>

            @if (!user()) {
                <div class="flex items-center gap-2">
                    <input id="userWithEmployee" type="checkbox" [checked]="withEmployee()" (change)="toggleEmployee($any($event.target).checked)" />
                    <label for="userWithEmployee" class="font-medium">Crear también su empleado</label>
                </div>

                @if (withEmployee()) {
                    <div formGroupName="employee" class="flex flex-col gap-6">
                        <div>
                            <label for="newEmployeeFirstName" class="block font-medium mb-2">Nombre</label>
                            <input pInputText id="newEmployeeFirstName" autocomplete="off" formControlName="firstName" class="w-full" />
                            <app-field-error [control]="form.controls.employee.controls.firstName" />
                        </div>
                        <div>
                            <label for="newEmployeeLastName" class="block font-medium mb-2">Apellido</label>
                            <input pInputText id="newEmployeeLastName" autocomplete="off" formControlName="lastName" class="w-full" />
                            <app-field-error [control]="form.controls.employee.controls.lastName" />
                        </div>
                        <div>
                            <label for="newEmployeeCode" class="block font-medium mb-2">Código (opcional)</label>
                            <input pInputText id="newEmployeeCode" autocomplete="off" formControlName="employeeCode" class="w-full" />
                            <app-field-error [control]="form.controls.employee.controls.employeeCode" />
                        </div>
                        <div>
                            <label for="newEmployeePhone" class="block font-medium mb-2">Teléfono (opcional)</label>
                            <input pInputText id="newEmployeePhone" type="tel" autocomplete="off" formControlName="phone" class="w-full" />
                            <app-field-error [control]="form.controls.employee.controls.phone" />
                        </div>
                    </div>
                }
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
        role: new FormControl<Role | null>(null, Validators.required),
        password: new FormControl('', {
            nonNullable: true,
            validators: [Validators.maxLength(128), (control) => (control.value && !PASSWORD_RULE.test(control.value) ? { passwordPolicy: true } : null)]
        }),
        employee: new FormGroup({
            employeeCode: new FormControl('', { nonNullable: true, validators: Validators.maxLength(30) }),
            firstName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
            lastName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
            phone: new FormControl('', { nonNullable: true, validators: Validators.maxLength(30) })
        })
    });
    protected readonly showPassword = signal(false);
    protected readonly withEmployee = signal(false);
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    ngOnInit(): void {
        const user = this.user();
        // Deshabilitado, el grupo no cuenta en la validez del formulario ni en su valor.
        this.form.controls.employee.disable();

        if (user) {
            this.form.patchValue({ email: user.email, role: user.role });
        }
    }

    protected toggleEmployee(enabled: boolean): void {
        this.withEmployee.set(enabled);

        if (enabled) {
            this.form.controls.employee.enable();
        } else {
            this.form.controls.employee.disable();
        }
    }

    /** Contraseña aleatoria que cumple la política; queda visible para que el administrador pueda copiarla. */
    protected generate(): void {
        const pick = (chars: string) => chars[randomBelow(chars.length)];
        const all = LOWER + UPPER + DIGITS;
        const chars = [pick(LOWER), pick(UPPER), pick(DIGITS), ...Array.from({ length: 13 }, () => pick(all))];

        for (let i = chars.length - 1; i > 0; i--) {
            const j = randomBelow(i + 1);
            [chars[i], chars[j]] = [chars[j], chars[i]];
        }

        this.form.controls.password.setValue(chars.join(''));
        this.form.controls.password.markAsDirty();
        this.showPassword.set(true);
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

        const { email, role, password } = this.form.getRawValue();
        const user = this.user();
        const request = user
            ? this.users.update(user.id, { email, role: role!, version: user.version, password: password || undefined })
            : this.users.create(email, role!, password || undefined, this.withEmployee() ? this.employeeData() : undefined);

        request.subscribe({
            next: (result) => this.saved.emit(result),
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private employeeData(): NewEmployee {
        const { employeeCode, firstName, lastName, phone } = this.form.controls.employee.getRawValue();

        return { employeeCode: employeeCode.trim() || null, firstName, lastName, phone: phone.trim() || null };
    }

    private showFailure(error: ApiError): void {
        // El aviso de estos dos casos ya lo mostró el interceptor.
        if (error.isModifiedConflict || error.isUnavailable) {
            this.outdated.emit();
        } else if (error.code === 'identity.email_in_use' || error.code === 'identity.invalid_email') {
            this.form.controls.email.setErrors({ server: error.message });
            this.form.controls.email.markAsTouched();
        } else if (error.code === 'employees.code_taken') {
            this.form.controls.employee.controls.employeeCode.setErrors({ server: error.message });
            this.form.controls.employee.controls.employeeCode.markAsTouched();
        } else if (error.code === 'identity.weak_password') {
            this.form.controls.password.setErrors({ server: error.message });
            this.form.controls.password.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
