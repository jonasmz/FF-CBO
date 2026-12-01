import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { CashState } from '@/app/core/cash/cash-state';
import { PageRequest } from '@/app/core/api/page';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { CashApi, CashEntry, CashEntryType } from '../cash-api';
import { MovementDialog } from './movement-dialog';

const TYPE_LABELS: Record<CashEntryType, string> = {
    CASH_IN: 'Ingreso',
    CASH_OUT: 'Egreso',
    SALE: 'Venta',
    PRODUCT_VOID: 'Anulación',
    COURTESY: 'Cortesía',
    REFUND: 'Reintegro'
};

/** Asientos de la sesión abierta (RU-04-04) y registro de movimientos. */
@Component({
    selector: 'app-cash-entries',
    imports: [ButtonModule, DateTimePipe, MoneyPipe, PagedTable, MovementDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h2 class="text-xl! m-0!">Asientos</h2>
                <p-button label="Nuevo movimiento" icon="pi pi-plus" styleClass="min-h-[44px]" (onClick)="recording.set(true)" />
            </div>

            <app-paged-table [source]="source()" emptyMessage="Todavía no hay asientos.">
                <ng-template #columns>
                    <tr>
                        <th>Hora</th>
                        <th>Tipo</th>
                        <th class="text-right!">Importe</th>
                        <th>Motivo</th>
                        <th>Relacionado</th>
                    </tr>
                </ng-template>
                <ng-template #row let-entry>
                    <tr>
                        <td class="whitespace-nowrap">{{ entry.occurredAt | dateTime }}</td>
                        <td>{{ typeLabel(entry) }}</td>
                        <td class="text-right! whitespace-nowrap font-medium" [class.text-red-700]="entry.amount < 0" [class.dark:text-red-400]="entry.amount < 0">{{ entry.amount > 0 ? '+' : '' }}{{ entry.amount | money }}</td>
                        <td class="wrap-anywhere">{{ entry.description ?? '—' }}</td>
                        <td class="whitespace-nowrap">{{ related(entry) }}</td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (recording()) {
            <app-movement-dialog [sessionId]="sessionId()" (saved)="onSaved()" (outdated)="onOutdated()" (closed)="recording.set(false)" />
        }`
})
export class CashEntries {
    private readonly api = inject(CashApi);
    private readonly cash = inject(CashState);

    readonly sessionId = input.required<number>();

    protected readonly recording = signal(false);

    private readonly revision = signal(0);

    // Una fuente nueva vuelve a la primera página, donde queda el asiento recién registrado.
    protected readonly source = computed(() => {
        this.revision();
        const sessionId = this.sessionId();

        return (request: PageRequest) => this.api.entries(sessionId, request);
    });

    protected typeLabel(entry: CashEntry): string {
        return TYPE_LABELS[entry.entryType];
    }

    /** El origen de un asiento que no es manual: la venta, el ajuste o el reintegro. */
    protected related(entry: CashEntry): string {
        if (entry.saleId !== null) return `Venta #${entry.saleId}`;
        if (entry.saleAdjustmentId !== null) return `Ajuste #${entry.saleAdjustmentId}`;
        if (entry.saleRefundId !== null) return `Reintegro #${entry.saleRefundId}`;

        return '—';
    }

    protected onSaved(): void {
        this.recording.set(false);
        this.revision.update((value) => value + 1);
    }

    protected onOutdated(): void {
        this.recording.set(false);
        // Vuelve a leer la caja y, con ella, los asientos.
        this.cash.reset();
    }
}
