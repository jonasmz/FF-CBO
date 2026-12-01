import { ChangeDetectionStrategy, Component, OnInit, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormArray, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { CheckboxModule } from '@openng/optimus-ui/checkbox';
import { MessageModule } from '@openng/optimus-ui/message';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { correctedQuantities } from '@/app/features/reversals/corrected-quantities';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney, formatQuantity } from '@/app/shared/format/format';
import { MoneyInput } from '@/app/shared/money-input/money-input';
import { maxRefundUnit } from '@/app/shared/money/money';
import { QuantityInput } from '@/app/shared/quantity-input/quantity-input';
import { Sale } from '../sales-api';
import { handleSaveFailure } from './dialog-failure';
import { SaleStore } from './sale-store';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Un motivo en blanco cuenta como vacío. */
function notBlank(control: AbstractControl<string>): ValidationErrors | null {
    return control.value.trim() ? null : { required: true };
}

function lineForm(maxUnit: number) {
    return new FormGroup({
        /** Vacía o 0: la línea no entra en el reintegro. */
        quantity: new FormControl<number | null>(null, Validators.max(999999999.999)),
        unitAmount: new FormControl<number | null>(maxUnit, [Validators.required, Validators.min(0.01), Validators.max(maxUnit)]),
        restock: new FormControl(false, { nonNullable: true })
    });
}

/** Solicitud de un reintegro, con el importe unitario máximo propuesto (RU-06-06). Se crea cada vez que se abre. */
@Component({
    selector: 'app-refund-dialog',
    imports: [ReactiveFormsModule, ButtonModule, CheckboxModule, ...APP_DIALOG, MessageModule, TextareaModule, FieldError, MoneyInput, QuantityInput],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Solicitar reintegro" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!submitting()" [closeOnEscape]="!submitting()" [style]="{ width: 'min(32rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            @for (line of lines; track line.itemId; let index = $index) {
                <fieldset class="m-0 p-0 border-0 border-b border-surface pb-4">
                    <legend class="font-medium break-words p-0">{{ line.label }}</legend>
                    <small class="block text-muted-color mb-3">{{ line.hint }}</small>
                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                        <div>
                            <label [for]="'refundQuantity' + index" class="block mb-2">Cantidad</label>
                            <app-quantity-input [inputId]="'refundQuantity' + index" [control]="line.form.controls.quantity" />
                            <app-field-error [control]="line.form.controls.quantity" />
                        </div>
                        <div>
                            <label [for]="'refundUnit' + index" class="block mb-2">Importe unitario</label>
                            <app-money-input [inputId]="'refundUnit' + index" [control]="line.form.controls.unitAmount" />
                            <app-field-error [control]="line.form.controls.unitAmount" />
                        </div>
                    </div>
                    <div class="flex items-center gap-2 min-h-[44px]" [formGroup]="line.form">
                        <p-checkbox [inputId]="'refundRestock' + index" formControlName="restock" [binary]="true" />
                        <label [for]="'refundRestock' + index" class="flex flex-1 self-stretch items-center cursor-pointer">Reponer stock</label>
                    </div>
                </fieldset>
            } @empty {
                <p class="text-muted-color m-0">No queda ninguna cantidad por reintegrar.</p>
            }

            <div>
                <label for="refundReason" class="block font-medium mb-2">Motivo</label>
                <textarea pTextarea id="refundReason" formControlName="reason" rows="3" maxlength="500" class="w-full"></textarea>
                <app-field-error [control]="form.controls.reason" />
            </div>

            <small class="text-muted-color">Un administrador debe confirmarlo e indicar cómo se devuelve el dinero.</small>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" label="Solicitar" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="submitting() || lines.length === 0" />
            </div>
        </form>
    </p-dialog>`
})
export class RefundDialog implements OnInit {
    private readonly store = inject(SaleStore);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    /** La venta al abrir el diálogo. */
    readonly sale = input.required<Sale>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        reason: new FormControl('', { nonNullable: true, validators: [notBlank, Validators.maxLength(500)] }),
        lines: new FormArray<ReturnType<typeof lineForm>>([])
    });

    /** Las líneas a las que les queda cantidad por corregir. */
    protected lines: { itemId: number; label: string; hint: string; form: ReturnType<typeof lineForm> }[] = [];

    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    ngOnInit(): void {
        const { items, totalAmount, subtotalAmount } = this.sale();
        const corrected = correctedQuantities(this.store.adjustments(), this.store.refunds());

        this.lines = items.flatMap((item) => {
            const used = corrected.get(item.id);
            const available = Math.round(item.quantity * 1000) - (used ? used.voided + used.courtesy + used.refunded : 0);

            if (available <= 0) {
                return [];
            }

            const maxUnit = maxRefundUnit(item.unitPrice, totalAmount, subtotalAmount);

            return [
                {
                    itemId: item.id,
                    label: `${item.itemName}${item.notes ? ` (${item.notes})` : ''}`,
                    hint: `Disponible: ${formatQuantity(available / 1000)} · hasta ${formatMoney(maxUnit, this.settings.currency())} por unidad`,
                    form: lineForm(maxUnit)
                }
            ];
        });

        for (const line of this.lines) {
            this.form.controls.lines.push(line.form);
        }
    }

    protected submit(): void {
        if (this.submitting()) {
            return;
        }

        const { reason } = this.form.getRawValue();
        const included = this.lines.filter((line) => (line.form.controls.quantity.value ?? 0) > 0);
        // Solo se validan las líneas que entran en el reintegro.
        const invalid = this.form.controls.reason.invalid || included.some((line) => line.form.invalid);

        this.failure.set(included.length === 0 ? 'Indique la cantidad de al menos una línea.' : null);

        if (invalid || included.length === 0) {
            this.form.markAllAsTouched();
            return;
        }

        this.submitting.set(true);

        this.store
            .requestRefund({
                reason: reason.trim(),
                items: included.map((line) => {
                    const { quantity, unitAmount, restock } = line.form.getRawValue();

                    // La inclusión y los validadores garantizan ambos importes.
                    return { saleItemId: line.itemId, quantity: quantity!, unitAmount: unitAmount!, restock };
                })
            })
            .subscribe({
                next: (refund) => {
                    this.notifier.success('Reintegro solicitado', `Total: ${formatMoney(refund.totalAmount, this.settings.currency())}, pendiente de confirmación.`);
                    this.closed.emit();
                },
                error: (error: ApiError) => {
                    this.submitting.set(false);

                    if (handleSaveFailure(error, this.form, this.notifier, (message) => this.failure.set(message), 'No se solicitó el reintegro')) {
                        this.closed.emit();
                    }
                }
            });
    }
}
