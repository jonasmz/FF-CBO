import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectButtonModule } from '@openng/optimus-ui/selectbutton';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatQuantity } from '@/app/shared/format/format';
import { Ingredient, IngredientsApi, StockMovement } from './ingredients-api';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

export type ManualMovement = 'WASTE' | 'ADJUSTMENT';

type Direction = 'ADD' | 'SUBTRACT';

/** Un motivo en blanco cuenta como vacío. */
function notBlank(control: AbstractControl<string>): ValidationErrors | null {
    return control.value.trim() ? null : { required: true };
}

/**
 * Merma o ajuste (RU-07-02). La cantidad se escribe en positivo; en el ajuste se elige si suma o resta.
 * Se crea cada vez que se abre.
 */
@Component({
    selector: 'app-stock-movement-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, InputNumberModule, MessageModule, SelectButtonModule, TextareaModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog
        [header]="(kind() === 'WASTE' ? 'Registrar merma de ' : 'Ajustar stock de ') + ingredient().name"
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

            @if (kind() === 'ADJUSTMENT') {
                <div>
                    <span id="movementDirectionLabel" class="block font-medium mb-2">Operación</span>
                    <p-selectbutton formControlName="direction" [options]="directions" optionLabel="label" optionValue="value" [allowEmpty]="false" ariaLabelledBy="movementDirectionLabel" class="flex! w-full [&>*]:flex-1 [&>*]:min-h-[44px]" />
                    <app-field-error [control]="form.controls.direction" />
                </div>
            }

            <div>
                <label for="movementQuantity" class="block font-medium mb-2">Cantidad ({{ ingredient().baseUnit }})</label>
                <p-inputnumber inputId="movementQuantity" formControlName="quantity" mode="decimal" locale="es-AR" [maxFractionDigits]="4" styleClass="w-full" inputStyleClass="w-full min-h-[44px]" />
                <app-field-error [control]="form.controls.quantity" />
            </div>

            <div>
                <label for="movementReason" class="block font-medium mb-2">Motivo</label>
                <textarea pTextarea id="movementReason" formControlName="reason" rows="3" maxlength="500" class="w-full"></textarea>
                <app-field-error [control]="form.controls.reason" />
            </div>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" label="Registrar" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="submitting()" />
            </div>
        </form>
    </p-dialog>`
})
export class StockMovementDialog {
    private readonly api = inject(IngredientsApi);
    private readonly notifier = inject(Notifier);

    readonly ingredient = input.required<Ingredient>();

    readonly kind = input.required<ManualMovement>();

    readonly saved = output<StockMovement>();

    /** No se sabe si el movimiento se aplicó, o el ingrediente ya no lo admite: hay que releerlo (RU-G-05). */
    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly directions: { value: Direction; label: string }[] = [
        { value: 'ADD', label: 'Sumar' },
        { value: 'SUBTRACT', label: 'Restar' }
    ];

    protected readonly form = new FormGroup({
        // Sin valor inicial: se elige en cada ajuste. La merma no lo usa.
        direction: new FormControl<Direction | null>(null),
        quantity: new FormControl<number | null>(null, [Validators.required, Validators.min(0.0001), Validators.max(9999999999.9999)]),
        reason: new FormControl('', { nonNullable: true, validators: [notBlank, Validators.maxLength(500)] })
    });
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    protected submit(): void {
        if (this.submitting()) {
            return;
        }

        const { direction, quantity, reason } = this.form.getRawValue();
        const missingDirection = this.kind() === 'ADJUSTMENT' && !direction;

        if (missingDirection) {
            this.form.controls.direction.setErrors({ required: true });
        }

        if (this.form.invalid || missingDirection) {
            this.form.markAllAsTouched();
            return;
        }

        this.submitting.set(true);
        this.failure.set(null);

        const { id, name, baseUnit } = this.ingredient();
        // El validador garantiza que la cantidad está cargada.
        const data = { reason: reason.trim() };
        const request = this.kind() === 'WASTE' ? this.api.recordWaste(id, { ...data, quantity: quantity! }) : this.api.recordAdjustment(id, { ...data, quantityDelta: direction === 'SUBTRACT' ? -quantity! : quantity! });

        request.subscribe({
            next: (movement) => {
                const sign = movement.quantityDelta > 0 ? '+' : '';

                this.notifier.success(this.kind() === 'WASTE' ? 'Merma registrada' : 'Ajuste registrado', `${name}: ${sign}${formatQuantity(movement.quantityDelta, 4)} ${baseUnit}.`);
                this.saved.emit(movement);
            },
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        if (error.code === 'ingredients.inactive' || error.status === 404) {
            this.notifier.warn('No se registró el movimiento', error.message);
            this.outdated.emit();
        } else if (error.isUnavailable || error.isModifiedConflict) {
            // El aviso ya lo mostró el interceptor.
            this.outdated.emit();
        } else if (error.code === 'ingredients.stock_out_of_range') {
            this.form.controls.quantity.setErrors({ server: error.message });
            this.form.controls.quantity.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
