import { ChangeDetectionStrategy, Component, OnInit, inject, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { Observable } from 'rxjs';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { FieldError } from '@/app/shared/field-error/field-error';
import { Supplier, SuppliersApi } from './suppliers-api';

/** Alta y edición de un proveedor. Se crea cada vez que se abre. */
@Component({
    selector: 'app-supplier-dialog',
    imports: [ReactiveFormsModule, InputTextModule, FieldError, EntityDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="supplier() ? 'Editar proveedor' : 'Nuevo proveedor'"
        [submitLabel]="supplier() ? 'Guardar' : 'Crear proveedor'"
        [form]="form"
        [save]="save"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="supplierName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="supplierName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <label for="supplierContactName" class="block font-medium mb-2">Contacto (opcional)</label>
                <input pInputText id="supplierContactName" autocomplete="off" formControlName="contactName" class="w-full" />
                <app-field-error [control]="form.controls.contactName" />
            </div>

            <div>
                <label for="supplierPhone" class="block font-medium mb-2">Teléfono (opcional)</label>
                <input pInputText id="supplierPhone" type="tel" autocomplete="off" formControlName="phone" class="w-full" />
                <app-field-error [control]="form.controls.phone" />
            </div>

            <div>
                <label for="supplierEmail" class="block font-medium mb-2">Correo (opcional)</label>
                <input pInputText id="supplierEmail" type="email" autocomplete="off" formControlName="email" class="w-full" />
                <app-field-error [control]="form.controls.email" />
            </div>

            <div>
                <label for="supplierAddress" class="block font-medium mb-2">Dirección (opcional)</label>
                <input pInputText id="supplierAddress" autocomplete="off" formControlName="address" class="w-full" />
                <app-field-error [control]="form.controls.address" />
            </div>
        </div>
    </app-entity-dialog>`
})
export class SupplierDialog implements OnInit {
    private readonly suppliers = inject(SuppliersApi);

    /** `null` para un alta. */
    readonly supplier = input<Supplier | null>(null);

    readonly saved = output<Supplier>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
        contactName: new FormControl('', { nonNullable: true, validators: Validators.maxLength(120) }),
        phone: new FormControl('', { nonNullable: true, validators: Validators.maxLength(30) }),
        // El formato lo valida la API: su regla difiere de la del navegador.
        email: new FormControl('', { nonNullable: true, validators: Validators.maxLength(320) }),
        address: new FormControl('', { nonNullable: true, validators: Validators.maxLength(255) })
    });

    ngOnInit(): void {
        const supplier = this.supplier();

        if (supplier) {
            this.form.setValue({ name: supplier.name, contactName: supplier.contactName ?? '', phone: supplier.phone ?? '', email: supplier.email ?? '', address: supplier.address ?? '' });
        }
    }

    protected readonly save = (): Observable<Supplier> => {
        const { name, contactName, phone, email, address } = this.form.getRawValue();
        // Un opcional vacío se envía sin valor: la API rechaza un correo vacío.
        const data = { name, contactName: contactName.trim() || null, phone: phone.trim() || null, email: email.trim() || null, address: address.trim() || null };
        const supplier = this.supplier();

        return supplier ? this.suppliers.update(supplier.id, { ...data, isActive: supplier.isActive, version: supplier.version }) : this.suppliers.create(data);
    };
}
