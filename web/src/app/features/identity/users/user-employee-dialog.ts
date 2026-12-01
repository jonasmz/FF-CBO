import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectModule } from '@openng/optimus-ui/select';
import { ApiError } from '@/app/core/api/api-error';
import { Employee, EmployeesApi } from '@/app/features/administration/employees/employees-api';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { StateView } from '@/app/shared/state-view/state-view';
import { UserAccount, UsersApi } from './users-api';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Vínculo de un usuario con un empleado. Se crea cada vez que se abre. */
@Component({
    selector: 'app-user-employee-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, MessageModule, SelectModule, FieldError, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Empleado vinculado" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!submitting()" [closeOnEscape]="!submitting()" [style]="{ width: 'min(28rem, 95vw)' }">
        <p class="mt-0 break-all">{{ user().email }}</p>

        <app-state-view [loading]="employees.isLoading()" [error]="employees.error()" (retry)="employees.reload()">
            <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
                @if (failure(); as message) {
                    <p-message severity="error" role="alert">{{ message }}</p-message>
                }

                <div>
                    <label for="userEmployee" class="block font-medium mb-2">Empleado</label>
                    <p-select
                        inputId="userEmployee"
                        formControlName="employeeId"
                        [options]="options()"
                        placeholder="Sin empleado"
                        [showClear]="true"
                        [filter]="true"
                        filterPlaceholder="Buscar por código o nombre"
                        emptyMessage="No hay empleados activos."
                        emptyFilterMessage="Sin coincidencias."
                        appendTo="body"
                        [fluid]="true"
                    />
                    <app-field-error [control]="form.controls.employeeId" />
                </div>

                <div class="flex justify-end gap-2">
                    <p-button label="Volver" severity="secondary" [outlined]="true" [disabled]="submitting()" (onClick)="closed.emit()" />
                    <p-button type="submit" label="Guardar" [loading]="submitting()" [disabled]="submitting()" />
                </div>
            </form>
        </app-state-view>
    </p-dialog>`
})
export class UserEmployeeDialog implements OnInit {
    private readonly users = inject(UsersApi);
    private readonly employeesApi = inject(EmployeesApi);

    readonly user = input.required<UserAccount>();

    readonly saved = output<UserAccount>();

    /** El listado quedó desactualizado o no se sabe si la operación se aplicó: hay que releerlo (RU-G-05, RU-G-06). */
    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly employees = rxResource({ stream: () => this.employeesApi.all() });

    /** Solo los activos (RU-02-04), más el vinculado actual aunque ya no lo esté. */
    protected readonly options = computed(() => {
        const current = this.user().employeeId;
        const all = this.employees.hasValue() ? this.employees.value() : [];

        return all.filter((employee) => employee.isActive || employee.id === current).map((employee) => ({ value: employee.id, label: employeeLabel(employee) }));
    });

    protected readonly form = new FormGroup({ employeeId: new FormControl<number | null>(null) });
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    ngOnInit(): void {
        this.form.setValue({ employeeId: this.user().employeeId });
    }

    protected submit(): void {
        if (this.submitting()) {
            return;
        }

        this.submitting.set(true);
        this.failure.set(null);

        this.users.linkEmployee(this.user().id, this.form.getRawValue().employeeId).subscribe({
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
        } else if (error.code === 'employees.already_linked' || error.code === 'employees.inactive' || error.code === 'employees.not_found') {
            this.form.controls.employeeId.setErrors({ server: error.message });
            this.form.controls.employeeId.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}

function employeeLabel(employee: Employee): string {
    const name = [employee.employeeCode, `${employee.firstName} ${employee.lastName}`].filter(Boolean).join(' · ');

    return employee.isActive ? name : `${name} (inactivo)`;
}
