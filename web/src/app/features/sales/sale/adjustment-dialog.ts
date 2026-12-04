import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { CheckboxModule } from '@openng/optimus-ui/checkbox';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectModule } from '@openng/optimus-ui/select';
import { SelectButtonModule } from '@openng/optimus-ui/selectbutton';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { AdjustmentType } from '@/app/features/reversals/adjustments-api';
import { ADJUSTMENT_TYPES } from '@/app/features/reversals/reversal-labels';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney, formatQuantity } from '@/app/shared/format/format';
import { QuantityInput } from '@/app/shared/quantity-input/quantity-input';
import { Sale } from '../sales-api';
import { handleSaveFailure } from './dialog-failure';
import { SaleStore } from './sale-store';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Opción del selector de línea para bonificar la venta completa. */
const WHOLE_SALE = 0;

/** Un motivo en blanco cuenta como vacío. */
function notBlank(control: AbstractControl<string>): ValidationErrors | null {
    return control.value.trim() ? null : { required: true };
}

/** Solicitud de una anulación o una cortesía (RU-06-01). Se crea cada vez que se abre. */
@Component({
    selector: 'app-adjustment-dialog',
    imports: [ReactiveFormsModule, ButtonModule, CheckboxModule, ...APP_DIALOG, MessageModule, SelectModule, SelectButtonModule, TextareaModule, FieldError, QuantityInput],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog [header]="settings.requiresReversalApproval() ? 'Solicitar ajuste' : 'Registrar ajuste'" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!submitting()" [closeOnEscape]="!submitting()" [style]="{ width: 'min(28rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <span id="adjustmentTypeLabel" class="block font-medium mb-2">Tipo</span>
                <p-selectbutton formControlName="adjustmentType" [options]="types" optionLabel="label" optionValue="value" [allowEmpty]="false" ariaLabelledBy="adjustmentTypeLabel" class="flex! w-full [&>*]:flex-1 [&>*]:min-h-[44px]" />
                <app-field-error [control]="form.controls.adjustmentType" />
            </div>

            <div>
                <label for="adjustmentItem" class="block font-medium mb-2">Producto</label>
                <p-select inputId="adjustmentItem" formControlName="saleItemId" [options]="lines()" optionLabel="label" optionValue="value" placeholder="Elegir" appendTo="body" styleClass="w-full min-h-[44px] items-center" />
                <app-field-error [control]="form.controls.saleItemId" />
            </div>

            @if (byLine()) {
                <div>
                    <label for="adjustmentQuantity" class="block font-medium mb-2">Cantidad</label>
                    <app-quantity-input inputId="adjustmentQuantity" [control]="form.controls.quantity" />
                    <app-field-error [control]="form.controls.quantity" />
                </div>
            }

            @if (isVoid()) {
                <div class="flex items-center gap-2 min-h-[44px]">
                    <p-checkbox inputId="adjustmentRestock" formControlName="restock" [binary]="true" />
                    <label for="adjustmentRestock" class="flex flex-1 self-stretch items-center cursor-pointer">Reponer stock</label>
                </div>
            }

            <div>
                <label for="adjustmentReason" class="block font-medium mb-2">Motivo</label>
                <textarea pTextarea id="adjustmentReason" formControlName="reason" rows="3" maxlength="500" class="w-full"></textarea>
                <app-field-error [control]="form.controls.reason" />
            </div>

            <small class="text-muted-color">El importe se calcula al registrarlo. {{ settings.requiresReversalApproval() ? 'Un administrador debe confirmarlo.' : 'Se confirma en el momento.' }}</small>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" [label]="settings.requiresReversalApproval() ? 'Solicitar' : 'Confirmar'" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="submitting()" />
            </div>
        </form>
    </p-dialog>`
})
export class AdjustmentDialog implements OnInit {
    private readonly store = inject(SaleStore);
    private readonly notifier = inject(Notifier);
    protected readonly settings = inject(AppSettings);

    /** La venta al abrir el diálogo. */
    readonly sale = input.required<Sale>();

    readonly closed = output<void>();

    protected readonly types = (Object.keys(ADJUSTMENT_TYPES) as AdjustmentType[]).map((value) => ({ value, label: ADJUSTMENT_TYPES[value] }));

    protected readonly form = new FormGroup({
        adjustmentType: new FormControl<AdjustmentType>('PRODUCT_VOID', { nonNullable: true }),
        saleItemId: new FormControl<number | null>(null, Validators.required),
        quantity: new FormControl<number | null>(1, [Validators.required, Validators.min(0.001), Validators.max(999999999.999)]),
        restock: new FormControl(false, { nonNullable: true }),
        reason: new FormControl('', { nonNullable: true, validators: [notBlank, Validators.maxLength(500)] })
    });

    private readonly values = toSignal(this.form.valueChanges, { initialValue: this.form.value });

    protected readonly isVoid = computed(() => (this.values().adjustmentType ?? 'PRODUCT_VOID') === 'PRODUCT_VOID');

    protected readonly byLine = computed(() => this.values().saleItemId !== WHOLE_SALE);

    protected readonly lines = computed(() => {
        const lines = this.sale().items.map((item) => ({ value: item.id, label: `${formatQuantity(item.quantity)} × ${item.itemName}${item.notes ? ` (${item.notes})` : ''}` }));

        return this.isVoid() ? lines : [{ value: WHOLE_SALE, label: 'Venta completa' }, ...lines];
    });

    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    constructor() {
        const { adjustmentType, saleItemId, quantity } = this.form.controls;

        // Solo una cortesía admite la venta completa.
        adjustmentType.valueChanges.subscribe((type) => {
            if (type === 'PRODUCT_VOID' && saleItemId.value === WHOLE_SALE) {
                saleItemId.setValue(null);
            }
        });
        // Sin línea no hay cantidad que validar.
        saleItemId.valueChanges.subscribe((item) => {
            if (item === WHOLE_SALE) {
                quantity.disable();
            } else {
                quantity.enable();
            }
        });
    }

    ngOnInit(): void {
        if (this.sale().items.length === 1) {
            this.form.controls.saleItemId.setValue(this.sale().items[0].id);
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

        const { adjustmentType, saleItemId, quantity, restock, reason } = this.form.getRawValue();
        const wholeSale = saleItemId === WHOLE_SALE;

        this.store
            .requestAdjustment({
                adjustmentType,
                saleItemId: wholeSale ? null : saleItemId,
                quantity: wholeSale ? null : quantity,
                restock: adjustmentType === 'PRODUCT_VOID' && restock,
                reason: reason.trim()
            })
            .subscribe({
                next: (adjustment) => {
                    const amount = `${ADJUSTMENT_TYPES[adjustment.adjustmentType]} por ${formatMoney(adjustment.amount, this.settings.currency())}`;

                    if (adjustment.status === 'CONFIRMED') {
                        this.notifier.success('Ajuste confirmado', `${amount}.`);
                    } else {
                        this.notifier.success('Ajuste solicitado', `${amount}, pendiente de confirmación.`);
                    }
                    this.closed.emit();
                },
                error: (error: ApiError) => {
                    this.submitting.set(false);

                    if (handleSaveFailure(error, this.form, this.notifier, (message) => this.failure.set(message), 'No se solicitó el ajuste')) {
                        this.closed.emit();
                    }
                }
            });
    }
}
