import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { CheckboxModule } from '@openng/optimus-ui/checkbox';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectModule } from '@openng/optimus-ui/select';
import { Notifier } from '@/app/core/notifications/notifier';
import { drawerPulse, renderTicket } from '@/app/core/printing/escpos';
import { PrintAgent, PrinterError } from '@/app/core/printing/print-agent';
import { PrinterSettings } from '@/app/core/printing/printer-settings';
import { AppSettings } from '@/app/core/settings/app-settings';
import { FieldError } from '@/app/shared/field-error/field-error';
import { TicketPreview } from '@/app/shared/ticket-preview/ticket-preview';
import { testTicketLines } from './test-ticket';

type Action = 'test' | 'drawer';

/** Impresora de esta PC: agente, impresora elegida, opciones y pruebas (SPEC-F10). */
@Component({
    selector: 'app-printer-page',
    imports: [ReactiveFormsModule, ButtonModule, CheckboxModule, InputTextModule, MessageModule, SelectModule, FieldError, TicketPreview],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-5xl flex flex-col gap-6">
        <h1 class="text-2xl! m-0">Impresora</h1>
        <p class="m-0 text-muted-color">La impresora de tickets se elige en cada PC y navegador. Los usuarios de esta PC la comparten.</p>

        @switch (agent.status()) {
            @case ('checking') {
                <p-message severity="secondary">Buscando el agente de impresión…</p-message>
            }
            @case ('offline') {
                <p-message severity="warn">
                    No se pudo conectar con el agente de impresión. Revise que esté instalado y corriendo en esta PC, y que el navegador tenga permiso para acceder a la red local. Un administrador puede descargarlo desde Administración → Agente de impresión.
                </p-message>
            }
            @case ('ready') {
                <p-message severity="success">Agente de impresión conectado (versión {{ agent.version() }}).</p-message>
            }
        }

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-8">
            <form [formGroup]="form" (ngSubmit)="save()" class="flex flex-col gap-4" novalidate>
                <div>
                    <label for="printerName" class="block font-medium mb-2">Impresora</label>
                    <p-select inputId="printerName" formControlName="printer" [options]="printerOptions()" placeholder="Elija una impresora" [showClear]="true" appendTo="body" [fluid]="true" />
                    @if (missing()) {
                        <small class="block mt-1 text-orange-600">La impresora guardada, {{ settings.printer() }}, no figura en esta PC.</small>
                    }
                </div>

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

                <div class="flex flex-wrap justify-end gap-2">
                    <p-button label="Buscar de nuevo" icon="pi pi-refresh" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="agent.status() === 'checking'" (onClick)="agent.refresh()" />
                    <p-button type="submit" label="Guardar" styleClass="min-h-[44px]" />
                </div>

                <div class="flex flex-wrap gap-2 border-t border-surface pt-4">
                    <p-button label="Imprimir prueba" icon="pi pi-print" styleClass="min-h-[44px]" [loading]="busy() === 'test'" [disabled]="busy() !== null" (onClick)="test()" />
                    <p-button label="Abrir cajón" icon="pi pi-inbox" severity="secondary" styleClass="min-h-[44px]" [loading]="busy() === 'drawer'" [disabled]="busy() !== null" (onClick)="drawer()" />
                </div>
                <small class="text-muted-color">Las pruebas usan las opciones guardadas.</small>
            </form>

            <section aria-labelledby="printerPreviewTitle">
                <h2 id="printerPreviewTitle" class="text-lg! mt-0 mb-3">Vista previa de la prueba</h2>
                <app-ticket-preview [lines]="preview()" label="Vista previa del ticket de prueba" />
            </section>
        </div>
    </div>`
})
export class PrinterPage implements OnInit {
    protected readonly agent = inject(PrintAgent);
    protected readonly settings = inject(PrinterSettings);
    private readonly appSettings = inject(AppSettings);
    private readonly notifier = inject(Notifier);

    protected readonly busy = signal<Action | null>(null);

    protected readonly form = new FormGroup({
        printer: new FormControl<string | null>(this.settings.printer()),
        openDrawer: new FormControl(this.settings.openDrawer(), { nonNullable: true }),
        codePage: new FormControl<number | null>(this.settings.codePage(), [Validators.required, Validators.min(0), Validators.max(255), Validators.pattern(/^\d+$/)])
    });

    /** Las del agente, más la guardada si ya no figura, para no perderla al guardar otra opción. */
    protected readonly printerOptions = computed(() => {
        const saved = this.settings.printer();
        const names = this.agent.printers();

        return (saved && !names.includes(saved) ? [saved, ...names] : names).map((name) => ({ label: name, value: name }));
    });

    protected readonly missing = computed(() => this.agent.status() === 'ready' && !!this.settings.printer() && !this.agent.printers().includes(this.settings.printer()!));

    protected readonly preview = computed(() => testTicketLines(this.appSettings.name(), this.settings.codePage(), this.appSettings.timeZone(), new Date().toISOString()));

    ngOnInit(): void {
        void this.agent.refresh();
    }

    protected save(): void {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        const { printer, openDrawer, codePage } = this.form.getRawValue();

        this.settings.save({ printer: printer || null, openDrawer, codePage: Number(codePage) });
        this.notifier.success('Opciones guardadas');
    }

    protected test(): Promise<void> {
        const codePage = this.settings.codePage();
        const lines = testTicketLines(this.appSettings.name(), codePage, this.appSettings.timeZone(), new Date().toISOString());

        return this.run('test', () => this.agent.print(this.settings.printer(), renderTicket(lines, { codePage })));
    }

    protected drawer(): Promise<void> {
        return this.run('drawer', () => this.agent.print(this.settings.printer(), Uint8Array.from(drawerPulse())));
    }

    private async run(action: Action, operation: () => Promise<void>): Promise<void> {
        if (this.busy() !== null) {
            return;
        }

        this.busy.set(action);

        try {
            await operation();
            this.notifier.success(action === 'test' ? 'Prueba enviada a la impresora' : 'Cajón abierto');
        } catch (error) {
            this.notifier.error('Impresora', error instanceof PrinterError ? error.message : 'No se pudo completar la operación.');
        } finally {
            this.busy.set(null);
        }
    }
}
