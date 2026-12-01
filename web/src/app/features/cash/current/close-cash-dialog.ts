import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { CashSession } from '@/app/core/cash/cash-session';
import { CashState } from '@/app/core/cash/cash-state';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Confirm } from '@/app/shared/confirm/confirm';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney } from '@/app/shared/format/format';
import { CashApi, SESSION_GONE_CODES } from '../cash-api';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Cierre de la caja: pide solo lo contado (RU-04-05). Se crea cada vez que se abre. */
@Component({
    selector: 'app-close-cash-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, InputNumberModule, MessageModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Cerrar caja" [visible]="true" (visibleChange)="dismissed.emit()" [modal]="true" [draggable]="false" [closable]="!busy()" [closeOnEscape]="!busy()" [style]="{ width: 'min(28rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <label for="countedAmount" class="block font-medium mb-2">Efectivo contado</label>
                <p-inputnumber inputId="countedAmount" formControlName="countedAmount" mode="decimal" locale="es-AR" [maxFractionDigits]="2" styleClass="w-full" inputStyleClass="w-full min-h-[44px]" />
                <app-field-error [control]="form.controls.countedAmount" />
            </div>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="busy()" (onClick)="dismissed.emit()" />
                <p-button type="submit" label="Cerrar caja" severity="danger" styleClass="min-h-[44px]" [loading]="busy()" [disabled]="busy()" />
            </div>
        </form>
    </p-dialog>`
})
export class CloseCashDialog {
    private readonly api = inject(CashApi);
    private readonly cash = inject(CashState);
    private readonly confirm = inject(Confirm);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    readonly sessionId = input.required<number>();

    /** La sesión ya cerrada, con su arqueo. */
    readonly completed = output<CashSession>();

    /** El diálogo debe cerrarse sin arqueo que mostrar. */
    readonly dismissed = output<void>();

    protected readonly form = new FormGroup({
        countedAmount: new FormControl<number | null>(null, [Validators.required, Validators.min(0), Validators.max(999999999999.99)])
    });
    /** Desde que se pide la confirmación hasta que responde la API (RU-G-04). */
    protected readonly busy = signal(false);
    protected readonly failure = signal<string | null>(null);

    protected async submit(): Promise<void> {
        if (this.busy()) {
            return;
        }

        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        this.busy.set(true);
        this.failure.set(null);

        // El validador garantiza que el monto está cargado.
        const countedAmount = this.form.getRawValue().countedAmount!;
        const accepted = await this.confirm.ask({
            header: 'Confirmar cierre',
            message: `Se cerrará la caja con ${formatMoney(countedAmount, this.settings.currency())} contados. Una caja cerrada no se reabre. ¿Cerrar la caja?`,
            acceptLabel: 'Cerrar caja',
            danger: true
        });

        if (!accepted) {
            this.busy.set(false);
            return;
        }

        this.api.close(this.sessionId(), countedAmount).subscribe({
            next: (session) => {
                this.notifier.success('Caja cerrada', `Contado: ${formatMoney(session.countedClosingAmount, this.settings.currency())}.`);
                this.completed.emit(session);
                this.cash.apply(null);
            },
            error: (error: ApiError) => {
                this.busy.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        if (SESSION_GONE_CODES.includes(error.code)) {
            this.notifier.warn('No se cerró la caja', error.message);
            this.cash.reset();
            this.dismissed.emit();
        } else if (error.isUnavailable) {
            // El aviso ya lo mostró el interceptor. Se relee antes de permitir repetir (RU-G-05).
            this.cash.reset();
            this.dismissed.emit();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
