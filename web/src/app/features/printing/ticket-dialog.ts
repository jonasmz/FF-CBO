import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { Notifier } from '@/app/core/notifications/notifier';
import { renderTicket } from '@/app/core/printing/escpos';
import { PrintAgent, PrinterError } from '@/app/core/printing/print-agent';
import { PrinterSettings } from '@/app/core/printing/printer-settings';
import { APP_DIALOG } from '@/app/shared/return-focus/return-focus';
import { TicketPreview } from '@/app/shared/ticket-preview/ticket-preview';
import { SaleTicketData, saleTicketLines } from './sale-ticket';

/** Datos del ticket, salvo el instante de impresión, que se toma al abrir y al imprimir. */
export type TicketSource = Omit<SaleTicketData, 'printedAt'>;

/** Vista previa e impresión del ticket de una venta completada (SPEC-F10). Se crea cada vez que se abre. */
@Component({
    selector: 'app-ticket-dialog',
    imports: [RouterLink, ButtonModule, MessageModule, ...APP_DIALOG, TicketPreview],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<p-dialog [header]="'Ticket de la venta #' + source().sale.id" [visible]="true" (visibleChange)="closed.emit()" [modal]="true" [draggable]="false" [closable]="!printing()" [closeOnEscape]="!printing()" [style]="{ width: 'min(36rem, 95vw)' }">
        <div class="flex flex-col gap-4">
            @if (failure(); as message) {
                <p-message severity="error" role="alert">
                    <span>{{ message }} <a routerLink="/printer" class="underline" (click)="closed.emit()">Configurar la impresora</a></span>
                </p-message>
            }

            <app-ticket-preview [lines]="lines()" [label]="'Vista previa del ticket de la venta ' + source().sale.id" />

            @if (opensDrawer()) {
                <small class="text-muted-color">Al imprimir se abre el cajón.</small>
            }

            <div class="flex justify-end gap-2">
                <p-button label="Cerrar" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [disabled]="printing()" (onClick)="closed.emit()" />
                <p-button label="Imprimir" icon="pi pi-print" styleClass="min-h-[44px]" [loading]="printing()" [disabled]="printing()" (onClick)="print()" />
            </div>
        </div>
    </p-dialog>`
})
export class TicketDialog {
    private readonly agent = inject(PrintAgent);
    private readonly settings = inject(PrinterSettings);
    private readonly notifier = inject(Notifier);

    readonly source = input.required<TicketSource>();

    readonly closed = output<void>();

    protected readonly printing = signal(false);
    protected readonly failure = signal<string | null>(null);

    private readonly openedAt = new Date().toISOString();

    protected readonly lines = computed(() => saleTicketLines({ ...this.source(), printedAt: this.openedAt }));

    /** RU-10-06: con cobros que afectan la caja y la opción de la PC activa. */
    protected readonly opensDrawer = computed(() => {
        const { sale, paymentMethods } = this.source();

        return this.settings.openDrawer() && sale.payments.some((payment) => paymentMethods.find((method) => method.id === payment.paymentMethodId)?.affectsCashBalance);
    });

    protected async print(): Promise<void> {
        if (this.printing()) {
            return;
        }

        this.printing.set(true);
        this.failure.set(null);

        try {
            const lines = saleTicketLines({ ...this.source(), printedAt: new Date().toISOString() });

            await this.agent.print(this.settings.printer(), renderTicket(lines, { codePage: this.settings.codePage(), openDrawer: this.opensDrawer() }));
            this.notifier.success('Ticket enviado a la impresora');
            this.closed.emit();
        } catch (error) {
            this.failure.set(error instanceof PrinterError ? error.message : 'No se pudo imprimir el ticket.');
        } finally {
            this.printing.set(false);
        }
    }
}
