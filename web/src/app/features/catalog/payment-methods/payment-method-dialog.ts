import { ChangeDetectionStrategy, Component, OnInit, inject, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CheckboxModule } from '@openng/optimus-ui/checkbox';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { Observable } from 'rxjs';
import { FieldError } from '@/app/shared/field-error/field-error';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { PaymentMethod, PaymentMethodsApi } from './payment-methods-api';

@Component({
    selector: 'app-payment-method-dialog',
    imports: [ReactiveFormsModule, CheckboxModule, InputTextModule, FieldError, EntityDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="method() ? 'Editar medio de pago' : 'Nuevo medio de pago'"
        [submitLabel]="method() ? 'Guardar' : 'Crear medio de pago'"
        [form]="form"
        [save]="save"
        [codeFields]="{ 'payment_methods.code_taken': 'code', 'payment_methods.name_taken': 'name', 'payment_methods.balance_locked': 'affectsCashBalance' }"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="paymentMethodCode" class="block font-medium mb-2">Código</label>
                <input pInputText id="paymentMethodCode" autocomplete="off" formControlName="code" class="w-full uppercase" />
                <app-field-error [control]="form.controls.code" />
            </div>

            <div>
                <label for="paymentMethodName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="paymentMethodName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <div class="flex items-center gap-2">
                    <p-checkbox inputId="paymentMethodCash" formControlName="affectsCashBalance" [binary]="true" />
                    <label for="paymentMethodCash">Afecta el efectivo de la caja</label>
                </div>
                <app-field-error [control]="form.controls.affectsCashBalance" />
            </div>
        </div>
    </app-entity-dialog>`
})
export class PaymentMethodDialog implements OnInit {
    private readonly paymentMethods = inject(PaymentMethodsApi);

    /** `null` para un alta. */
    readonly method = input<PaymentMethod | null>(null);

    readonly saved = output<PaymentMethod>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        code: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30)] }),
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(80)] }),
        affectsCashBalance: new FormControl(false, { nonNullable: true })
    });

    ngOnInit(): void {
        const method = this.method();

        if (method) {
            this.form.setValue({ code: method.code, name: method.name, affectsCashBalance: method.affectsCashBalance });
        }
    }

    protected readonly save = (): Observable<PaymentMethod> => {
        const data = this.form.getRawValue();
        const method = this.method();

        return method ? this.paymentMethods.update(method.id, { ...data, isActive: method.isActive, version: method.version }) : this.paymentMethods.create(data);
    };
}
