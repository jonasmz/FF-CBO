import { ChangeDetectionStrategy, Component, OnInit, inject, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { SelectModule } from '@openng/optimus-ui/select';
import { Observable } from 'rxjs';
import { FieldError } from '@/app/shared/field-error/field-error';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { DISCOUNT_TYPE_NAMES, Discount, DiscountType, DiscountsApi } from './discounts-api';

@Component({
    selector: 'app-discount-dialog',
    imports: [ReactiveFormsModule, InputNumberModule, InputTextModule, SelectModule, FieldError, EntityDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="discount() ? 'Editar descuento' : 'Nuevo descuento'"
        [submitLabel]="discount() ? 'Guardar' : 'Crear descuento'"
        [form]="form"
        [save]="save"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="discountName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="discountName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <label for="discountType" class="block font-medium mb-2">Tipo</label>
                <p-select inputId="discountType" formControlName="discountType" [options]="types" appendTo="body" styleClass="w-full" />
                <app-field-error [control]="form.controls.discountType" />
            </div>

            <div>
                <label for="discountValue" class="block font-medium mb-2">{{ form.controls.discountType.value === 'PERCENTAGE' ? 'Porcentaje' : 'Importe' }}</label>
                <p-inputnumber inputId="discountValue" formControlName="value" mode="decimal" locale="es-AR" [maxFractionDigits]="2" styleClass="w-full" inputStyleClass="w-full" />
                <app-field-error [control]="form.controls.value" />
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-6">
                <div>
                    <label for="discountStart" class="block font-medium mb-2">Desde (opcional)</label>
                    <input #start pInputText id="discountStart" type="date" formControlName="startDate" class="w-full" (blur)="checkDate(start, form.controls.startDate)" />
                    <app-field-error [control]="form.controls.startDate" />
                </div>

                <div>
                    <label for="discountEnd" class="block font-medium mb-2">Hasta (opcional)</label>
                    <input #end pInputText id="discountEnd" type="date" formControlName="endDate" class="w-full" (blur)="checkDate(end, form.controls.endDate)" />
                    <app-field-error [control]="form.controls.endDate" />
                </div>
            </div>
        </div>
    </app-entity-dialog>`
})
export class DiscountDialog implements OnInit {
    private readonly discounts = inject(DiscountsApi);

    /** `null` para un alta. */
    readonly discount = input<Discount | null>(null);

    readonly saved = output<Discount>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly types = Object.entries(DISCOUNT_TYPE_NAMES).map(([value, label]) => ({ value, label }));

    // Los límites según el tipo los valida la API (RU-G-01).
    protected readonly form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
        discountType: new FormControl<DiscountType>('PERCENTAGE', { nonNullable: true, validators: Validators.required }),
        value: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01), Validators.max(9999999999.99)]),
        startDate: new FormControl('', { nonNullable: true }),
        endDate: new FormControl('', { nonNullable: true })
    });

    ngOnInit(): void {
        const discount = this.discount();

        if (discount) {
            const { name, discountType, value, startDate, endDate } = discount;
            this.form.setValue({ name, discountType, value, startDate: startDate ?? '', endDate: endDate ?? '' });
        }
    }

    /** Una fecha a medio escribir llega vacía: sin este aviso se guardaría sin ese límite. */
    protected checkDate(field: HTMLInputElement, control: FormControl<string>): void {
        if (field.validity.badInput) {
            control.setErrors({ server: 'La fecha está incompleta.' });
            control.markAsTouched();
        }
    }

    protected readonly save = (): Observable<Discount> => {
        const { name, discountType, value, startDate, endDate } = this.form.getRawValue();
        // Los validadores garantizan que el valor está cargado.
        const data = { name, discountType, value: value!, startDate: startDate || null, endDate: endDate || null };
        const discount = this.discount();

        return discount ? this.discounts.update(discount.id, { ...data, isActive: discount.isActive, version: discount.version }) : this.discounts.create(data);
    };
}
