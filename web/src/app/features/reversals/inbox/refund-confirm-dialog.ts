import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { PaymentMethod } from '@/app/features/catalog/payment-methods/payment-methods-api';
import { Confirm } from '@/app/shared/confirm/confirm';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney } from '@/app/shared/format/format';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { MoneyInput } from '@/app/shared/money-input/money-input';
import { unassignedAmount } from '@/app/shared/money/money';
import { Refund, RefundPaymentData, RefundsApi } from '../refunds-api';
import { InboxSupport } from './inbox-support';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Rechazos tras los que hay que volver a partir de la bandeja. */
const OUTDATED_CODES = ['refunds.not_pending', 'refunds.not_found', 'payment_methods.inactive', 'payment_methods.not_found'];

function paymentForm() {
    return new FormGroup({
        /** Vacío o 0: no se devuelve por ese medio. */
        amount: new FormControl<number | null>(null, Validators.max(999999999999.99)),
        reference: new FormControl('', { nonNullable: true, validators: Validators.maxLength(255) })
    });
}

/**
 * Confirmación de un reintegro con sus devoluciones, que deben sumar el total (RU-06-08). Se crea cada vez que
 * se abre.
 */
@Component({
    selector: 'app-refund-confirm-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, InputTextModule, MessageModule, FieldError, MoneyInput, MoneyPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Confirmar reintegro" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!busy()" [closeOnEscape]="!busy()" [style]="{ width: 'min(32rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <p class="m-0 break-words">{{ detail() }}</p>

            @for (payment of payments; track payment.method.id; let index = $index) {
                <fieldset class="m-0 p-0 border-0">
                    <legend class="font-medium break-words p-0 mb-2">{{ payment.method.name }}</legend>
                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-3" [formGroup]="payment.form">
                        <div>
                            <label [for]="'returnAmount' + index" class="block mb-2">Importe</label>
                            <app-money-input [inputId]="'returnAmount' + index" [control]="payment.form.controls.amount" />
                            <app-field-error [control]="payment.form.controls.amount" />
                        </div>
                        <div>
                            <label [for]="'returnReference' + index" class="block mb-2">Referencia (opcional)</label>
                            <input pInputText [id]="'returnReference' + index" formControlName="reference" maxlength="255" autocomplete="off" class="w-full min-h-[44px]" />
                            <app-field-error [control]="payment.form.controls.reference" />
                        </div>
                    </div>
                </fieldset>
            }

            <p class="flex justify-between gap-4 text-xl m-0" aria-live="polite">
                <span>{{ unassigned() < 0 ? 'Sobra' : 'Falta repartir' }}</span>
                <span class="font-semibold whitespace-nowrap">{{ (unassigned() < 0 ? -unassigned() : unassigned()) | money }}</span>
            </p>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="busy()" (onClick)="closed.emit()" />
                <p-button type="submit" label="Confirmar" styleClass="min-h-[44px]" [loading]="busy()" [disabled]="busy() || unassigned() !== 0" />
            </div>
        </form>
    </p-dialog>`
})
export class RefundConfirmDialog implements OnInit {
    private readonly api = inject(RefundsApi);
    private readonly support = inject(InboxSupport);
    private readonly confirm = inject(Confirm);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    readonly refund = input.required<Refund>();

    /** Cómo se nombra el reintegro en la confirmación. */
    readonly detail = input.required<string>();

    /** Los medios activos. */
    readonly methods = input.required<PaymentMethod[]>();

    readonly closed = output<void>();

    /** El reintegro pudo cambiar: hay que releer la bandeja y la caja. */
    readonly changed = output<void>();

    protected readonly form = new FormGroup({ payments: new FormArray<ReturnType<typeof paymentForm>>([]) });

    protected payments: { method: PaymentMethod; form: ReturnType<typeof paymentForm> }[] = [];

    private readonly amounts = signal<(number | null)[]>([]);

    protected readonly unassigned = computed(() => unassignedAmount(this.refund().totalAmount, this.amounts()));

    /** Desde que se pide la confirmación hasta que responde la API (RU-G-04). */
    protected readonly busy = signal(false);
    protected readonly failure = signal<string | null>(null);

    constructor() {
        this.form.valueChanges.subscribe(() => this.amounts.set(this.payments.map((payment) => payment.form.controls.amount.value)));
    }

    ngOnInit(): void {
        this.payments = this.methods().map((method) => ({ method, form: paymentForm() }));

        for (const payment of this.payments) {
            this.form.controls.payments.push(payment.form);
        }
    }

    protected async submit(): Promise<void> {
        if (this.busy() || this.unassigned() !== 0) {
            return;
        }

        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        this.busy.set(true);
        this.failure.set(null);

        const included = this.payments.filter((payment) => (payment.form.controls.amount.value ?? 0) > 0);
        const payments: RefundPaymentData[] = included.map(({ method, form }) => {
            const { amount, reference } = form.getRawValue();

            return { paymentMethodId: method.id, amount: amount!, reference: reference.trim() || null };
        });
        const returns = included.map(({ method, form }) => `${formatMoney(form.controls.amount.value, this.settings.currency())} con ${method.name}`).join(' y ');
        const accepted = await this.confirm.ask({
            header: 'Confirmar devolución',
            message: `Se confirmará: ${this.detail()}. Se devolverán ${returns}. No se puede deshacer. ¿Confirmarlo?`,
            acceptLabel: 'Devolver'
        });

        if (!accepted) {
            this.busy.set(false);
            return;
        }

        this.api.confirm(this.refund().id, payments).subscribe({
            next: () => {
                this.notifier.success('Reintegro confirmado', `Se devolvieron ${returns}.`);
                this.finish();
            },
            error: (error: ApiError) => {
                this.busy.set(false);

                if (error.code === 'cash.session_required') {
                    this.finish();
                    void this.support.offerCash();
                } else if (error.isUnavailable || OUTDATED_CODES.includes(error.code)) {
                    // La falta de respuesta ya la avisó el interceptor.
                    if (!error.isUnavailable) {
                        this.notifier.warn('No se confirmó el reintegro', error.message);
                    }

                    this.finish();
                } else {
                    this.failure.set([error.message, ...Object.values(error.fieldErrors).flat()].join(' '));
                }
            }
        });
    }

    private finish(): void {
        this.changed.emit();
        this.closed.emit();
    }
}
