import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { CheckboxModule } from '@openng/optimus-ui/checkbox';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { Notifier } from '@/app/core/notifications/notifier';
import { drawerPulse, renderTicket } from '@/app/core/printing/escpos';
import { PrinterSettings } from '@/app/core/printing/printer-settings';
import { PrinterError, UsbPrinter } from '@/app/core/printing/usb-printer';
import { AppSettings } from '@/app/core/settings/app-settings';
import { FieldError } from '@/app/shared/field-error/field-error';
import { testTicketLines } from './test-ticket';

type Action = 'pair' | 'forget' | 'test' | 'drawer' | 'save';

/** Impresora de esta PC: vinculación, opciones y pruebas (SPEC-F10). */
@Component({
    selector: 'app-printer-page',
    imports: [ReactiveFormsModule, ButtonModule, CheckboxModule, InputTextModule, MessageModule, FieldError],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-3xl flex flex-col gap-6">
        <h1 class="text-2xl! m-0">Impresora</h1>
        <p class="m-0 text-muted-color">La impresora de tickets se vincula en cada PC y navegador. Los usuarios de esta PC la comparten.</p>

        @switch (printer.status()) {
            @case ('unsupported') {
                <p-message severity="warn">Este navegador no permite conectar impresoras USB. Use Chrome.</p-message>
            }
            @case ('unpaired') {
                <p-message severity="info">No hay una impresora vinculada y conectada. Conéctela por USB, enciéndala y vincúlela.</p-message>
                <div class="flex flex-wrap gap-2">
                    <p-button label="Vincular impresora" icon="pi pi-link" styleClass="min-h-[44px]" [loading]="busy() === 'pair'" [disabled]="busy() !== null" (onClick)="pair(false)" />
                    <p-button label="Buscar entre todos los dispositivos" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="busy() !== null" (onClick)="pair(true)" />
                </div>
            }
            @case ('ready') {
                <p-message severity="success">Vinculada: {{ printer.name() }}</p-message>
                <div class="flex flex-wrap gap-2">
                    <p-button label="Imprimir prueba" icon="pi pi-print" styleClass="min-h-[44px]" [loading]="busy() === 'test'" [disabled]="busy() !== null" (onClick)="test()" />
                    <p-button label="Abrir cajón" icon="pi pi-inbox" severity="secondary" styleClass="min-h-[44px]" [loading]="busy() === 'drawer'" [disabled]="busy() !== null" (onClick)="drawer()" />
                    <p-button label="Desvincular" icon="pi pi-times" severity="danger" [outlined]="true" styleClass="min-h-[44px]" [loading]="busy() === 'forget'" [disabled]="busy() !== null" (onClick)="forget()" />
                </div>
            }
        }

        <form [formGroup]="form" (ngSubmit)="save()" class="flex flex-col gap-4" novalidate>
            <h2 class="text-lg! m-0">Opciones de esta PC</h2>

            <div class="flex items-center gap-2 min-h-[44px]">
                <p-checkbox inputId="printerOpenDrawer" formControlName="openDrawer" [binary]="true" />
                <label for="printerOpenDrawer" class="flex flex-1 self-stretch items-center cursor-pointer">Abrir el cajón al imprimir un ticket con cobros en efectivo</label>
            </div>

            <div class="max-w-xs">
                <label for="printerCodePage" class="block font-medium mb-2">Tabla de caracteres</label>
                <input pInputText id="printerCodePage" type="number" inputmode="numeric" min="0" max="255" formControlName="codePage" class="w-full" />
                <app-field-error [control]="form.controls.codePage" />
                <small class="block mt-1 text-muted-color">Número de la tabla PC858 en la impresora. Cámbielo solo si los acentos de la prueba salen mal.</small>
            </div>

            <div class="flex justify-end">
                <p-button type="submit" label="Guardar" styleClass="min-h-[44px]" [disabled]="busy() !== null" />
            </div>
        </form>
    </div>`
})
export class PrinterPage {
    protected readonly printer = inject(UsbPrinter);
    private readonly settings = inject(PrinterSettings);
    private readonly appSettings = inject(AppSettings);
    private readonly notifier = inject(Notifier);

    protected readonly busy = signal<Action | null>(null);

    protected readonly form = new FormGroup({
        openDrawer: new FormControl(this.settings.openDrawer(), { nonNullable: true }),
        codePage: new FormControl<number | null>(this.settings.codePage(), [Validators.required, Validators.min(0), Validators.max(255), Validators.pattern(/^\d+$/)])
    });

    protected pair(anyDevice: boolean): Promise<void> {
        return this.run('pair', async () => {
            if (await this.printer.pair(anyDevice)) {
                this.notifier.success('Impresora vinculada', this.printer.name() ?? '');
            }
        });
    }

    protected forget(): Promise<void> {
        return this.run('forget', () => this.printer.forget());
    }

    protected test(): Promise<void> {
        const codePage = this.settings.codePage();
        const lines = testTicketLines(this.appSettings.name(), codePage, this.appSettings.timeZone(), new Date().toISOString());

        return this.run('test', () => this.printer.print(renderTicket(lines, { codePage })));
    }

    protected drawer(): Promise<void> {
        return this.run('drawer', () => this.printer.print(Uint8Array.from(drawerPulse())));
    }

    protected save(): void {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        const { openDrawer, codePage } = this.form.getRawValue();

        this.settings.save({ openDrawer, codePage: Number(codePage) });
        this.notifier.success('Opciones guardadas');
    }

    private async run(action: Action, operation: () => Promise<void>): Promise<void> {
        if (this.busy() !== null) {
            return;
        }

        this.busy.set(action);

        try {
            await operation();
        } catch (error) {
            this.notifier.error('Impresora', error instanceof PrinterError ? error.message : 'No se pudo completar la operación.');
        } finally {
            this.busy.set(null);
        }
    }
}
