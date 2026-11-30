import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectModule } from '@openng/optimus-ui/select';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { Employee } from '@/app/features/administration/employees/employees-api';
import { FieldError } from '@/app/shared/field-error/field-error';
import { employeeName } from '../employee-name';
import { Sale } from '../sales-api';
import { handleSaveFailure } from './dialog-failure';
import { SaleStore } from './sale-store';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

const EMPLOYEE_CODES = ['employees.inactive', 'employees.not_found'];

/** Empleado y observaciones de la venta, con la versión leída (RU-05-15). Se crea cada vez que se abre. */
@Component({
    selector: 'app-sale-details-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, MessageModule, SelectModule, TextareaModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Datos de la venta" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!submitting()" [closeOnEscape]="!submitting()" [style]="{ width: 'min(28rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <label for="saleEmployee" class="block font-medium mb-2">Atiende (opcional)</label>
                <p-select inputId="saleEmployee" formControlName="employeeId" [options]="options()" [showClear]="true" placeholder="Sin asignar" emptyMessage="No hay empleados activos." appendTo="body" styleClass="w-full min-h-[44px] items-center" />
                <app-field-error [control]="form.controls.employeeId" />
            </div>

            <div>
                <label for="saleNotes" class="block font-medium mb-2">Observaciones</label>
                <textarea pTextarea id="saleNotes" formControlName="notes" rows="4" maxlength="1000" class="w-full"></textarea>
                <app-field-error [control]="form.controls.notes" />
            </div>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" label="Guardar" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="submitting()" />
            </div>
        </form>
    </p-dialog>`
})
export class SaleDetailsDialog implements OnInit {
    private readonly store = inject(SaleStore);
    private readonly notifier = inject(Notifier);

    /** La venta al abrir el diálogo: de ella salen los valores y la versión. */
    readonly sale = input.required<Sale>();

    readonly employees = input.required<Employee[]>();

    readonly closed = output<void>();

    /** El empleado o la lista pueden haber cambiado: hay que releerla. */
    readonly employeeRejected = output<void>();

    /** Los activos y el que la venta ya tiene, que se puede conservar aunque esté inactivo. */
    protected readonly options = computed(() => {
        const current = this.sale().employeeId;
        const options = this.employees()
            .filter((employee) => employee.isActive || employee.id === current)
            .map((employee) => ({ label: employeeName(this.employees(), employee.id), value: employee.id }));

        return current === null || options.some((option) => option.value === current) ? options : [...options, { label: employeeName(this.employees(), current), value: current }];
    });

    protected readonly form = new FormGroup({
        employeeId: new FormControl<number | null>(null),
        notes: new FormControl('', { nonNullable: true, validators: Validators.maxLength(1000) })
    });
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    ngOnInit(): void {
        this.form.setValue({ employeeId: this.sale().employeeId, notes: this.sale().notes ?? '' });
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

        const { employeeId, notes } = this.form.getRawValue();

        this.store.updateDetails({ employeeId, notes: notes.trim() || null, version: this.sale().version }).subscribe({
            next: () => this.closed.emit(),
            error: (error: ApiError) => {
                this.submitting.set(false);

                if (EMPLOYEE_CODES.includes(error.code)) {
                    this.form.controls.employeeId.setValue(this.sale().employeeId);
                    this.failure.set(error.message);
                    this.employeeRejected.emit();
                } else if (handleSaveFailure(error, this.form, this.notifier, (message) => this.failure.set(message))) {
                    this.closed.emit();
                }
            }
        });
    }
}
