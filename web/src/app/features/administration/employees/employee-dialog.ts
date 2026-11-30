import { ChangeDetectionStrategy, Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { Employee, EmployeesApi } from './employees-api';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Alta y edición de un empleado. Se crea cada vez que se abre. */
@Component({
    selector: 'app-employee-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, InputTextModule, MessageModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog
        [header]="employee() ? 'Editar empleado' : 'Nuevo empleado'"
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
                <label for="employeeCode" class="block font-medium mb-2">Código (opcional)</label>
                <input pInputText id="employeeCode" autocomplete="off" formControlName="employeeCode" class="w-full" />
                <app-field-error [control]="form.controls.employeeCode" />
            </div>

            <div>
                <label for="employeeFirstName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="employeeFirstName" autocomplete="off" formControlName="firstName" class="w-full" />
                <app-field-error [control]="form.controls.firstName" />
            </div>

            <div>
                <label for="employeeLastName" class="block font-medium mb-2">Apellido</label>
                <input pInputText id="employeeLastName" autocomplete="off" formControlName="lastName" class="w-full" />
                <app-field-error [control]="form.controls.lastName" />
            </div>

            <div>
                <label for="employeePhone" class="block font-medium mb-2">Teléfono (opcional)</label>
                <input pInputText id="employeePhone" type="tel" autocomplete="off" formControlName="phone" class="w-full" />
                <app-field-error [control]="form.controls.phone" />
            </div>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" [label]="employee() ? 'Guardar' : 'Crear empleado'" [loading]="submitting()" [disabled]="submitting()" />
            </div>
        </form>
    </p-dialog>`
})
export class EmployeeDialog implements OnInit {
    private readonly employees = inject(EmployeesApi);

    /** `null` para un alta. */
    readonly employee = input<Employee | null>(null);

    readonly saved = output<Employee>();

    /** El listado quedó desactualizado o no se sabe si la operación se aplicó: hay que releerlo (RU-G-05, RU-G-06). */
    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        employeeCode: new FormControl('', { nonNullable: true, validators: Validators.maxLength(30) }),
        firstName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
        lastName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
        phone: new FormControl('', { nonNullable: true, validators: Validators.maxLength(30) })
    });
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    ngOnInit(): void {
        const employee = this.employee();

        if (employee) {
            this.form.setValue({ employeeCode: employee.employeeCode ?? '', firstName: employee.firstName, lastName: employee.lastName, phone: employee.phone ?? '' });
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

        const { employeeCode, firstName, lastName, phone } = this.form.getRawValue();
        const data = { employeeCode: employeeCode.trim() || null, firstName, lastName, phone: phone.trim() || null };
        const employee = this.employee();
        const request = employee ? this.employees.update(employee.id, { ...data, version: employee.version }) : this.employees.create(data);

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
        } else if (error.code === 'employees.code_taken') {
            this.form.controls.employeeCode.setErrors({ server: error.message });
            this.form.controls.employeeCode.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
