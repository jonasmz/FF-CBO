import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { CashState } from '@/app/core/cash/cash-state';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney } from '@/app/shared/format/format';
import { CashApi } from '../cash-api';

/** `common.unique_violation` es la respuesta a la apertura que pierde contra otra simultánea. */
const ALREADY_OPEN_CODES = ['cash.session_already_open', 'common.unique_violation'];

@Component({
    selector: 'app-open-cash-form',
    imports: [ReactiveFormsModule, ButtonModule, InputNumberModule, MessageModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p class="text-muted-color mt-0">La caja está cerrada. Para abrirla, ingrese el efectivo inicial.</p>

        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6 max-w-sm" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <label for="openingAmount" class="block font-medium mb-2">Monto inicial</label>
                <p-inputnumber inputId="openingAmount" formControlName="openingAmount" mode="decimal" locale="es-AR" [maxFractionDigits]="2" styleClass="w-full" inputStyleClass="w-full min-h-[44px]" />
                <app-field-error [control]="form.controls.openingAmount" />
            </div>

            <p-button type="submit" label="Abrir caja" icon="pi pi-lock-open" styleClass="w-full min-h-[44px]" [loading]="submitting()" [disabled]="submitting()" />
        </form>`
})
export class OpenCashForm {
    private readonly api = inject(CashApi);
    private readonly cash = inject(CashState);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    protected readonly form = new FormGroup({
        openingAmount: new FormControl<number | null>(null, [Validators.required, Validators.min(0), Validators.max(999999999999.99)])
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

        // El validador garantiza que el monto está cargado.
        this.api.open(this.form.getRawValue().openingAmount!).subscribe({
            next: (session) => {
                this.notifier.success('Caja abierta', `Monto inicial: ${formatMoney(session.openingAmount, this.settings.currency())}.`);
                this.cash.apply(session);
            },
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        if (ALREADY_OPEN_CODES.includes(error.code)) {
            this.notifier.warn('Ya hay una caja abierta', 'Se muestra la sesión actual.');
            this.cash.reset();
        } else if (error.isUnavailable) {
            // El aviso ya lo mostró el interceptor.
            this.cash.reset();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
