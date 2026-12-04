import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { CheckboxModule } from '@openng/optimus-ui/checkbox';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { tap } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { RestaurantSettings } from '@/app/core/settings/app-settings';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { StateView } from '@/app/shared/state-view/state-view';
import { SettingsApi } from './settings-api';

@Component({
    selector: 'app-settings',
    imports: [ReactiveFormsModule, ButtonModule, CheckboxModule, InputTextModule, MessageModule, FieldError, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-3xl">
        <h1 class="text-2xl!">Restaurante</h1>

        <app-state-view [loading]="resource.isLoading()" [error]="resource.error()" (retry)="resource.reload()">
            <form [formGroup]="form" (ngSubmit)="submit()" class="grid grid-cols-1 md:grid-cols-2 gap-6" novalidate>
                @if (failure(); as message) {
                    <p-message severity="error" role="alert" class="md:col-span-2">{{ message }}</p-message>
                }

                <div class="md:col-span-2">
                    <label for="settingsName" class="block font-medium mb-2">Nombre</label>
                    <input pInputText id="settingsName" formControlName="name" class="w-full" />
                    <app-field-error [control]="form.controls.name" />
                </div>

                <div class="md:col-span-2">
                    <label for="settingsAddress" class="block font-medium mb-2">Dirección</label>
                    <input pInputText id="settingsAddress" formControlName="address" class="w-full" />
                    <app-field-error [control]="form.controls.address" />
                </div>

                <div>
                    <label for="settingsPhone" class="block font-medium mb-2">Teléfono</label>
                    <input pInputText id="settingsPhone" type="tel" formControlName="phone" class="w-full" />
                    <app-field-error [control]="form.controls.phone" />
                </div>

                <div>
                    <label for="settingsEmail" class="block font-medium mb-2">Correo</label>
                    <input pInputText id="settingsEmail" type="email" formControlName="email" class="w-full" />
                    <app-field-error [control]="form.controls.email" />
                </div>

                <div>
                    <label for="settingsCurrency" class="block font-medium mb-2">Moneda</label>
                    <input pInputText id="settingsCurrency" formControlName="currencyCode" maxlength="3" autocapitalize="characters" class="w-full uppercase" />
                    <app-field-error [control]="form.controls.currencyCode" />
                    <small class="block mt-1 text-muted-color">Código de 3 letras, por ejemplo ARS.</small>
                </div>

                <div>
                    <label for="settingsTimeZone" class="block font-medium mb-2">Zona horaria</label>
                    <input pInputText id="settingsTimeZone" [value]="timeZone()" readonly class="w-full" />
                    <small class="block mt-1 text-muted-color">Se define en la instalación del sistema.</small>
                </div>

                <div class="md:col-span-2">
                    <div class="flex items-center gap-2 min-h-[44px]">
                        <p-checkbox inputId="settingsReversalApproval" formControlName="requiresReversalApproval" [binary]="true" />
                        <label for="settingsReversalApproval" class="flex flex-1 self-stretch items-center cursor-pointer font-medium">Las anulaciones, cortesías y reintegros requieren aprobación</label>
                    </div>
                    <small class="block mt-1 text-muted-color">Si está activo, quedan pendientes hasta que un administrador las confirme. Si no, se confirman al registrarlas. Siempre quedan auditadas.</small>
                </div>

                <div class="md:col-span-2 flex justify-end">
                    <p-button type="submit" label="Guardar" [loading]="submitting()" [disabled]="submitting()" />
                </div>
            </form>
        </app-state-view>
    </div>`
})
export class Settings {
    private readonly settings = inject(SettingsApi);
    private readonly notifier = inject(Notifier);

    protected readonly form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
        address: new FormControl('', { nonNullable: true, validators: Validators.maxLength(255) }),
        phone: new FormControl('', { nonNullable: true, validators: Validators.maxLength(30) }),
        email: new FormControl('', { nonNullable: true, validators: [Validators.email, Validators.maxLength(320)] }),
        currencyCode: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/^[A-Za-z]{3}$/)] }),
        requiresReversalApproval: new FormControl(true, { nonNullable: true })
    });
    protected readonly timeZone = signal('');
    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    /** Versión de los datos que muestra el formulario. */
    private version = '';

    protected readonly resource = rxResource({ stream: () => this.settings.get().pipe(tap((settings) => this.fill(settings))) });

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

        const { name, address, phone, email, currencyCode, requiresReversalApproval } = this.form.getRawValue();

        this.settings.update({ name, address: address.trim() || null, phone: phone.trim() || null, email: email.trim() || null, currencyCode, requiresReversalApproval, version: this.version }).subscribe({
            next: (saved) => {
                this.submitting.set(false);
                this.fill(saved);
                this.notifier.success('Configuración guardada');
            },
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private fill(settings: RestaurantSettings): void {
        this.version = settings.version;
        this.timeZone.set(settings.timeZone);
        this.failure.set(null);
        this.form.reset({
            name: settings.name,
            address: settings.address ?? '',
            phone: settings.phone ?? '',
            email: settings.email ?? '',
            currencyCode: settings.currencyCode,
            requiresReversalApproval: settings.requiresReversalApproval
        });
    }

    private showFailure(error: ApiError): void {
        // El aviso de estos dos casos ya lo mostró el interceptor; se relee sin sobrescribir (RU-G-05, RU-G-06).
        if (error.isModifiedConflict || error.isUnavailable) {
            this.resource.reload();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);
        }
    }
}
