import { ChangeDetectionStrategy, Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { FieldError } from '@/app/shared/field-error/field-error';
import { QuantityInput } from '@/app/shared/quantity-input/quantity-input';
import { SaleItem } from '../sales-api';
import { handleSaveFailure } from './dialog-failure';
import { SaleStore } from './sale-store';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/** Cantidad y observaciones de una línea, con la versión leída de la venta (RU-05-15). Se crea cada vez que se abre. */
@Component({
    selector: 'app-line-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, MessageModule, TextareaModule, FieldError, QuantityInput],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog [header]="item().itemName" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!submitting()" [closeOnEscape]="!submitting()" [style]="{ width: 'min(28rem, 95vw)' }">
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <div>
                <label for="lineQuantity" class="block font-medium mb-2">Cantidad</label>
                <app-quantity-input inputId="lineQuantity" [control]="form.controls.quantity" />
                <app-field-error [control]="form.controls.quantity" />
            </div>

            <div>
                <label for="lineNotes" class="block font-medium mb-2">Observaciones</label>
                <textarea pTextarea id="lineNotes" formControlName="notes" rows="3" maxlength="1000" class="w-full"></textarea>
                <app-field-error [control]="form.controls.notes" />
            </div>

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" label="Guardar" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="submitting()" />
            </div>
        </form>
    </p-dialog>`
})
export class LineDialog implements OnInit {
    private readonly store = inject(SaleStore);
    private readonly notifier = inject(Notifier);

    readonly item = input.required<SaleItem>();

    /** La de la venta al abrir el diálogo. */
    readonly version = input.required<string>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        quantity: new FormControl<number | null>(null, [Validators.required, Validators.min(0.001), Validators.max(999999999.999)]),
        notes: new FormControl('', { nonNullable: true, validators: Validators.maxLength(1000) })
    });
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    ngOnInit(): void {
        this.form.setValue({ quantity: this.item().quantity, notes: this.item().notes ?? '' });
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

        const { quantity, notes } = this.form.getRawValue();

        // El validador garantiza que la cantidad está cargada.
        this.store.updateItem(this.item().id, { quantity: quantity!, notes: notes.trim() || null, version: this.version() }).subscribe({
            next: () => this.closed.emit(),
            error: (error: ApiError) => {
                this.submitting.set(false);

                if (handleSaveFailure(error, this.form, this.notifier, (message) => this.failure.set(message))) {
                    this.closed.emit();
                }
            }
        });
    }
}
