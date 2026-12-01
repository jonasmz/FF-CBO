import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Confirm } from '@/app/shared/confirm/confirm';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney } from '@/app/shared/format/format';
import { Sale } from '../sales-api';
import { handleSaveFailure } from './dialog-failure';
import { SaleStore } from './sale-store';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Un motivo en blanco cuenta como vacío. */
function notBlank(control: AbstractControl<string>): ValidationErrors | null {
    return control.value.trim() ? null : { required: true };
}

/** Cancelación de una venta sin cobros, con su motivo (RU-05-12). Se crea cada vez que se abre. */
@Component({
    selector: 'app-cancel-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, MessageModule, TextareaModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Cancelar venta" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!busy()" [closeOnEscape]="!busy()" [style]="{ width: 'min(28rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <label for="cancelReason" class="block font-medium mb-2">Motivo</label>
                <textarea pTextarea id="cancelReason" formControlName="reason" rows="3" maxlength="500" class="w-full"></textarea>
                <app-field-error [control]="form.controls.reason" />
            </div>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="busy()" (onClick)="closed.emit()" />
                <p-button type="submit" label="Cancelar venta" severity="danger" styleClass="min-h-[44px]" [loading]="busy()" [disabled]="busy()" />
            </div>
        </form>
    </p-dialog>`
})
export class CancelDialog {
    private readonly store = inject(SaleStore);
    private readonly confirm = inject(Confirm);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    /** La venta al abrir el diálogo. */
    readonly sale = input.required<Sale>();

    /** Cómo se la nombra en pantalla. */
    readonly name = input.required<string>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        reason: new FormControl('', { nonNullable: true, validators: [notBlank, Validators.maxLength(500)] })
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

        const reason = this.form.getRawValue().reason.trim();
        const { id, totalAmount } = this.sale();
        const accepted = await this.confirm.ask({
            header: 'Confirmar cancelación',
            message: `Se cancelará ${this.name()} (venta #${id}) por ${formatMoney(totalAmount, this.settings.currency())}. Una venta cancelada no se recupera. ¿Cancelarla?`,
            acceptLabel: 'Cancelar venta',
            danger: true
        });

        // Mientras se confirmaba, la pantalla pudo pasar a otra venta.
        if (!accepted || this.store.sale()?.id !== id) {
            this.busy.set(false);
            return;
        }

        this.store.cancel(reason).subscribe({
            next: () => {
                this.notifier.success('Venta cancelada', `Venta #${id}.`);
                this.closed.emit();
            },
            error: (error: ApiError) => {
                this.busy.set(false);

                if (handleSaveFailure(error, this.form, this.notifier, (message) => this.failure.set(message), 'No se canceló la venta')) {
                    this.closed.emit();
                }
            }
        });
    }
}
