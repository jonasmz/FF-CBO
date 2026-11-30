import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { finalize } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { Confirm } from '@/app/shared/confirm/confirm';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { EmployeeDialog } from './employee-dialog';
import { Employee, EmployeesApi } from './employees-api';

@Component({
    selector: 'app-employees',
    imports: [ButtonModule, TagModule, PagedTable, EmployeeDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Empleados</h1>
                <p-button label="Nuevo empleado" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-paged-table [source]="source" emptyMessage="No hay empleados.">
                <ng-template #columns>
                    <tr>
                        <th>Código</th>
                        <th>Apellido y nombre</th>
                        <th>Teléfono</th>
                        <th>Estado</th>
                        <th class="text-right!">Acciones</th>
                    </tr>
                </ng-template>
                <ng-template #row let-employee>
                    <tr>
                        <td [class.text-muted-color]="!employee.isActive">{{ employee.employeeCode ?? '—' }}</td>
                        <td [class.text-muted-color]="!employee.isActive">{{ employee.lastName }}, {{ employee.firstName }}</td>
                        <td [class.text-muted-color]="!employee.isActive">{{ employee.phone ?? '—' }}</td>
                        <td>
                            <p-tag [value]="employee.isActive ? 'Activo' : 'Inactivo'" [severity]="employee.isActive ? 'success' : 'secondary'" />
                        </td>
                        <td>
                            <div class="flex justify-end gap-1">
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar a ' + fullName(employee)" title="Editar" [disabled]="changing()" (onClick)="open(employee)" />
                                @if (employee.isActive) {
                                    <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar a ' + fullName(employee)" title="Desactivar" [disabled]="changing()" (onClick)="deactivate(employee)" />
                                } @else {
                                    <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true" [ariaLabel]="'Activar a ' + fullName(employee)" title="Activar" [disabled]="changing()" (onClick)="setActive(employee, true)" />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (editing(); as dialog) {
            <app-employee-dialog [employee]="dialog.employee" (saved)="onSaved(dialog.employee, $event)" (outdated)="close(true)" (closed)="close(false)" />
        }`
})
export class Employees {
    private readonly employees = inject(EmployeesApi);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);

    private readonly table = viewChild.required(PagedTable);

    protected readonly source = (request: PageRequest) => this.employees.list(request);

    /** `null` con el diálogo cerrado; `employee: null` para un alta. */
    protected readonly editing = signal<{ employee: Employee | null } | null>(null);

    protected readonly changing = signal(false);

    protected fullName(employee: Employee): string {
        return `${employee.firstName} ${employee.lastName}`;
    }

    protected open(employee: Employee | null): void {
        this.editing.set({ employee });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);

        if (reload) {
            this.table().reload();
        }
    }

    protected onSaved(previous: Employee | null, employee: Employee): void {
        this.notifier.success(previous ? 'Empleado guardado' : 'Empleado creado', this.fullName(employee));
        this.close(true);
    }

    protected async deactivate(employee: Employee): Promise<void> {
        const accepted = await this.confirm.ask({
            header: 'Desactivar empleado',
            message: `${this.fullName(employee)} no podrá asignarse a operaciones nuevas. Su usuario, si tiene uno, se desactiva por separado. ¿Desactivar este empleado?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(employee, false);
        }
    }

    protected setActive(employee: Employee, active: boolean): void {
        if (this.changing()) {
            return;
        }

        this.changing.set(true);
        this.employees
            .setActive(employee.id, active)
            .pipe(finalize(() => this.changing.set(false)))
            .subscribe({
                next: () => {
                    this.notifier.success(active ? 'Empleado activado' : 'Empleado desactivado', this.fullName(employee));
                    this.table().reload();
                },
                error: (error: ApiError) => {
                    // Los demás avisos los muestra el interceptor.
                    if (error.status === 404) {
                        this.notifier.warn(active ? 'No se pudo activar' : 'No se pudo desactivar', error.message);
                    }

                    this.table().reload();
                }
            });
    }
}
