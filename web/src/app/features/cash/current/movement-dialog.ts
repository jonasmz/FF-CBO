import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { DialogModule } from '@openng/optimus-ui/dialog';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectButtonModule } from '@openng/optimus-ui/selectbutton';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney } from '@/app/shared/format/format';
import { CashApi, CashEntry, CashMovementType } from '../cash-api';

/** Rechazos que dependen del importe, y se muestran junto a él. */
const AMOUNT_CODES = ['cash.insufficient_cash', 'cash.expected_cash_out_of_range'];

/** La sesión cambió desde que se leyó: no admite más movimientos. */
const SESSION_GONE_CODES = ['cash.session_closed', 'cash.session_not_found'];

/** Un motivo en blanco cuenta como vacío. */
function notBlank(control: AbstractControl<string>): ValidationErrors | null {
    return control.value.trim() ? null : { required: true };
}

/** Registro de un ingreso o un egreso (RU-04-03). Se crea cada vez que se abre. */
@Component({
    selector: 'app-movement-dialog',
    imports: [ReactiveFormsModule, ButtonModule, DialogModule, InputNumberModule, MessageModule, SelectButtonModule, TextareaModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Nuevo movimiento" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!submitting()" [closeOnEscape]="!submitting()" [style]="{ width: 'min(28rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <span id="entryTypeLabel" class="block font-medium mb-2">Tipo</span>
                <p-selectbutton formControlName="entryType" [options]="types" optionLabel="label" optionValue="value" [allowEmpty]="false" ariaLabelledBy="entryTypeLabel" class="flex! w-full [&>*]:flex-1 [&>*]:min-h-[44px]" />
                <app-field-error [control]="form.controls.entryType" />
            </div>

            <div>
                <label for="movementAmount" class="block font-medium mb-2">Importe</label>
                <p-inputnumber inputId="movementAmount" formControlName="amount" mode="decimal" locale="es-AR" [maxFractionDigits]="2" styleClass="w-full" inputStyleClass="w-full min-h-[44px]" />
                <app-field-error [control]="form.controls.amount" />
            </div>

            <div>
                <label for="movementDescription" class="block font-medium mb-2">Motivo</label>
                <textarea pTextarea id="movementDescription" formControlName="description" rows="3" maxlength="500" class="w-full"></textarea>
                <app-field-error [control]="form.controls.description" />
            </div>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" label="Registrar" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="submitting()" />
            </div>
        </form>
    </p-dialog>`
})
export class MovementDialog {
    private readonly api = inject(CashApi);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    readonly sessionId = input.required<number>();

    readonly saved = output<CashEntry>();

    /** No se sabe si el movimiento se aplicó, o la caja ya no lo admite: hay que releerla (RU-G-05). */
    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly types: { value: CashMovementType; label: string }[] = [
        { value: 'CASH_IN', label: 'Ingreso' },
        { value: 'CASH_OUT', label: 'Egreso' }
    ];

    protected readonly form = new FormGroup({
        // Sin valor inicial: el tipo se elige en cada movimiento.
        entryType: new FormControl<CashMovementType | null>(null, Validators.required),
        amount: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01), Validators.max(999999999999.99)]),
        description: new FormControl('', { nonNullable: true, validators: [notBlank, Validators.maxLength(500)] })
    });
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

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

        const { entryType, amount, description } = this.form.getRawValue();

        // Los validadores garantizan que el tipo y el importe están cargados.
        this.api.recordMovement(this.sessionId(), { entryType: entryType!, amount: amount!, description: description.trim() }).subscribe({
            next: (entry) => {
                const label = entry.entryType === 'CASH_IN' ? 'Ingreso registrado' : 'Egreso registrado';

                this.notifier.success(label, `Importe: ${formatMoney(Math.abs(entry.amount), this.settings.currency())}.`);
                this.saved.emit(entry);
            },
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        if (SESSION_GONE_CODES.includes(error.code)) {
            this.notifier.warn('No se registró el movimiento', error.message);
            this.outdated.emit();
        } else if (error.isUnavailable) {
            // El aviso ya lo mostró el interceptor.
            this.outdated.emit();
        } else if (AMOUNT_CODES.includes(error.code)) {
            this.form.controls.amount.setErrors({ server: error.message });
            this.form.controls.amount.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
