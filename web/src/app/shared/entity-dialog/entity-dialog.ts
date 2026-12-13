import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { Observable } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';

/**
 * Diálogo de alta y edición de un registro. Los campos se proyectan, dentro de un contenedor con el mismo
 * `formGroup`. Se crea cada vez que se abre y conserva lo escrito ante cualquier rechazo.
 */
@Component({
    selector: 'app-entity-dialog',
    imports: [ReactiveFormsModule, ButtonModule, ...APP_DIALOG, MessageModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog [header]="header()" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!submitting()" [closeOnEscape]="!submitting()" [style]="{ width: 'min(' + width() + ', 95vw)' }">
        <form [formGroup]="form()" (ngSubmit)="submit()" class="flex flex-col gap-6" novalidate>
            @if (failure(); as message) {
                <p-message severity="error" role="alert">{{ message }}</p-message>
            }

            <ng-content />

            <div class="flex justify-end gap-2">
                <p-button label="Volver" severity="secondary" [outlined]="true" [disabled]="submitting()" (onClick)="closed.emit()" />
                <p-button type="submit" [label]="submitLabel()" [loading]="submitting()" [disabled]="submitting()" />
            </div>
        </form>
    </p-dialog>`
})
export class EntityDialog<T> {
    private readonly notifier = inject(Notifier);

    readonly header = input.required<string>();

    readonly submitLabel = input.required<string>();

    readonly form = input.required<FormGroup>();

    /** Ancho máximo, para los formularios con varias columnas. */
    readonly width = input('28rem');

    /** Se llama solo con el formulario válido. */
    readonly save = input.required<() => Observable<T>>();

    /** Campo del formulario en el que se muestra cada código de error, como los de unicidad. */
    readonly codeFields = input<Record<string, string>>({});

    readonly saved = output<T>();

    /** El listado quedó desactualizado o no se sabe si la operación se aplicó: hay que releerlo (RU-G-05, RU-G-06). */
    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    protected submit(): void {
        if (this.submitting()) {
            return;
        }

        if (this.form().invalid) {
            this.form().markAllAsTouched();
            return;
        }

        this.submitting.set(true);
        this.failure.set(null);

        this.save()().subscribe({
            next: (result) => this.saved.emit(result),
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private showFailure(error: ApiError): void {
        const field = this.codeFields()[error.code];
        const control = field ? this.form().get(field) : null;

        // El aviso de estos dos casos ya lo mostró el interceptor.
        if (error.isModifiedConflict || error.isUnavailable) {
            this.outdated.emit();
        } else if (control) {
            control.setErrors({ server: error.message });
            control.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form(), error).join(' ') || null);
        } else if (error.status === 404) {
            this.notifier.warn('No se pudo guardar', error.message);
            this.outdated.emit();
        } else {
            this.failure.set(error.message);
        }
    }
}
