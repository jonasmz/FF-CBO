import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { ApiError } from '@/app/core/api/api-error';
import { CashState } from '@/app/core/cash/cash-state';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { PaymentMethod } from '@/app/features/catalog/payment-methods/payment-methods-api';
import { Confirm } from '@/app/shared/confirm/confirm';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney } from '@/app/shared/format/format';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { MoneyInput } from '@/app/shared/money-input/money-input';
import { balanceAfter, changeDue } from '@/app/shared/money/money';
import { handleSaveFailure } from './dialog-failure';
import { SaleStore } from './sale-store';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

const METHOD_CODES = ['payment_methods.inactive', 'payment_methods.not_found'];

/** Rechazos que dependen del importe, y se muestran junto a él. */
const AMOUNT_CODES = ['sales.payment_exceeds_balance', 'cash.expected_cash_out_of_range'];

/** Cobro de la venta, con el saldo propuesto (RU-05-07). Se crea cada vez que se abre. */
@Component({
    selector: 'app-payment-dialog',
    imports: [ReactiveFormsModule, RouterLink, ButtonModule, ...APP_DIALOG, InputTextModule, MessageModule, FieldError, MoneyInput, MoneyPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog header="Cobrar" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!busy()" [closeOnEscape]="!busy()" [style]="{ width: 'min(28rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            @if (cashClosed()) {
                <p-message severity="warn" role="alert">La caja está cerrada. Para cobrar, primero hay que abrirla.</p-message>
                <p-button [attr.tabindex]="-1" label="Abrir caja" icon="pi pi-lock-open" styleClass="w-full min-h-[44px]" routerLink="/cash" />
            }

            @if (store.sale(); as sale) {
                <p class="flex justify-between gap-4 text-xl m-0">
                    <span>Saldo</span><span class="font-semibold whitespace-nowrap">{{ sale.balanceAmount | money }}</span>
                </p>
            }

            <div>
                <span id="paymentMethodLabel" class="block font-medium mb-2">Medio de pago</span>
                <div class="grid grid-cols-2 gap-2" role="group" aria-labelledby="paymentMethodLabel">
                    @for (option of options(); track option.id) {
                        <p-button [label]="option.name" styleClass="w-full h-full min-h-[44px]" [outlined]="option.id !== method()?.id" [ariaPressed]="option.id === method()?.id" [disabled]="busy()" (onClick)="choose(option.id)" />
                    }
                </div>
                <app-field-error [control]="form.controls.paymentMethodId" />
            </div>

            <div>
                <label for="paymentAmount" class="block font-medium mb-2">Importe a cobrar</label>
                <app-money-input inputId="paymentAmount" [control]="form.controls.amount" />
                <app-field-error [control]="form.controls.amount" />
                @if (remaining() !== null) {
                    <small class="block mt-2 text-muted-color">Saldo después del cobro: {{ remaining() | money }}</small>
                }
            </div>

            @if (method()?.affectsCashBalance) {
                <div>
                    <label for="paymentTendered" class="block font-medium mb-2">Paga con (opcional)</label>
                    <app-money-input inputId="paymentTendered" [control]="form.controls.tendered" />
                    <app-field-error [control]="form.controls.tendered" />
                    <div aria-live="polite">
                        @if (short()) {
                            <small class="block mt-2 text-red-700 dark:text-red-400">No alcanza para el importe a cobrar.</small>
                        } @else if (change() !== null) {
                            <p class="flex justify-between gap-4 text-xl mt-3 mb-0">
                                <span>Vuelto</span><span class="font-semibold whitespace-nowrap">{{ change() | money }}</span>
                            </p>
                        }
                    </div>
                </div>
            }

            <div>
                <label for="paymentReference" class="block font-medium mb-2">Referencia (opcional)</label>
                <input pInputText id="paymentReference" formControlName="reference" maxlength="255" autocomplete="off" class="w-full min-h-[44px]" />
                <app-field-error [control]="form.controls.reference" />
            </div>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="busy()" (onClick)="closed.emit()" />
                <p-button type="submit" label="Cobrar" styleClass="min-h-[44px]" [loading]="busy()" [disabled]="busy() || cashClosed() || short()" />
            </div>
        </form>
    </p-dialog>`
})
export class PaymentDialog implements OnInit {
    private readonly cash = inject(CashState);
    private readonly confirm = inject(Confirm);
    private readonly notifier = inject(Notifier);
    private readonly settings = inject(AppSettings);

    protected readonly store = inject(SaleStore);

    readonly methods = input.required<PaymentMethod[]>();

    readonly closed = output<void>();

    /** El medio o la lista pueden haber cambiado: hay que releerla. */
    readonly methodRejected = output<void>();

    protected readonly options = computed(() => this.methods().filter((method) => method.isActive));

    protected readonly form = new FormGroup({
        paymentMethodId: new FormControl<number | null>(null, Validators.required),
        amount: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01), Validators.max(999999999999.99)]),
        /** Solo para calcular el vuelto: no se envía (RU-05-08). */
        tendered: new FormControl<number | null>(null),
        reference: new FormControl('', { nonNullable: true, validators: Validators.maxLength(255) })
    });

    private readonly values = toSignal(this.form.valueChanges, { initialValue: this.form.value });

    protected readonly method = computed(() => this.options().find((method) => method.id === this.values().paymentMethodId));

    protected readonly remaining = computed(() => {
        const balance = this.store.sale()?.balanceAmount;
        const amount = this.values().amount;

        return balance === undefined || !amount ? null : balanceAfter(balance, amount);
    });

    /** `undefined` sin datos para calcularlo; `null` si lo que se paga no alcanza. */
    private readonly changeResult = computed(() => {
        const { amount, tendered } = this.values();
        const applies = this.method()?.affectsCashBalance;

        return applies && typeof amount === 'number' && typeof tendered === 'number' ? changeDue(tendered, amount) : undefined;
    });

    protected readonly change = computed(() => this.changeResult() ?? null);
    protected readonly short = computed(() => this.changeResult() === null);

    protected readonly cashClosed = computed(() => this.cash.session() === null);

    /** Desde que se pide la confirmación hasta que responde la API (RU-G-04). */
    protected readonly busy = signal(false);
    protected readonly failure = signal<string | null>(null);

    ngOnInit(): void {
        this.form.controls.amount.setValue(this.store.sale()?.balanceAmount ?? null);
        this.cash.reload();
    }

    protected choose(id: number): void {
        this.form.controls.paymentMethodId.setValue(id);
    }

    protected async submit(): Promise<void> {
        if (this.busy() || this.cashClosed() || this.short()) {
            return;
        }

        const method = this.method();
        const saleId = this.store.sale()?.id;

        if (this.form.invalid || !method) {
            this.form.markAllAsTouched();
            return;
        }

        this.busy.set(true);
        this.failure.set(null);

        const { amount, reference } = this.form.getRawValue();
        const change = this.change();
        const money = (value: number) => formatMoney(value, this.settings.currency());
        // El validador garantiza que el importe está cargado.
        const detail = `${money(amount!)} con ${method.name}.${change === null ? '' : ` Vuelto: ${money(change)}.`}`;
        const accepted = await this.confirm.ask({
            header: 'Confirmar cobro',
            message: `Se cobrarán ${detail} Un cobro no se puede editar ni eliminar. ¿Registrar el cobro?`,
            acceptLabel: 'Cobrar'
        });

        // Mientras se confirmaba, la pantalla pudo pasar a otra venta.
        if (!accepted || this.store.sale()?.id !== saleId) {
            this.busy.set(false);
            return;
        }

        this.store.pay({ paymentMethodId: method.id, amount: amount!, reference: reference.trim() || null }).subscribe({
            next: () => {
                this.notifier.success('Cobro registrado', detail);
                this.closed.emit();
            },
            error: (error: ApiError) => {
                this.busy.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        if (error.code === 'cash.session_required') {
            this.failure.set(error.message);
            this.cash.reload();
        } else if (METHOD_CODES.includes(error.code)) {
            this.form.controls.paymentMethodId.setValue(null);
            this.failure.set(error.message);
            this.methodRejected.emit();
        } else if (AMOUNT_CODES.includes(error.code)) {
            this.form.controls.amount.setErrors({ server: error.message });
            this.form.controls.amount.markAsTouched();
        } else if (handleSaveFailure(error, this.form, this.notifier, (message) => this.failure.set(message))) {
            this.closed.emit();
        }
    }
}
