import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectButtonModule } from '@openng/optimus-ui/selectbutton';
import { AdjustmentInbox } from './adjustment-inbox';
import { StatusFilter } from './inbox-support';
import { RefundInbox } from './refund-inbox';

type Tab = 'adjustments' | 'refunds';

const TABS: { value: Tab; label: string }[] = [
    { value: 'adjustments', label: 'Ajustes' },
    { value: 'refunds', label: 'Reintegros' }
];

const STATUS_FILTERS: { value: StatusFilter; label: string }[] = [
    { value: 'PENDING', label: 'Pendientes' },
    { value: 'CONFIRMED', label: 'Confirmadas' },
    { value: 'CANCELLED', label: 'Canceladas' },
    { value: 'ALL', label: 'Todas' }
];

/** Solicitudes de ajustes y de reintegros, que empiezan por las pendientes. */
@Component({
    selector: 'app-reversals',
    imports: [FormsModule, SelectButtonModule, AdjustmentInbox, RefundInbox],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <h1 class="text-2xl!">Anulaciones y reintegros</h1>

        <div class="flex flex-wrap justify-between gap-4 mb-4">
            <p-selectbutton [ngModel]="tab()" (ngModelChange)="tab.set($event)" [options]="tabs" optionLabel="label" optionValue="value" [allowEmpty]="false" ariaLabel="Tipo de solicitud" class="inline-flex! [&>*]:min-h-[44px]" />
            <p-selectbutton [ngModel]="status()" (ngModelChange)="status.set($event)" [options]="statusFilters" optionLabel="label" optionValue="value" [allowEmpty]="false" ariaLabel="Estado" class="inline-flex! flex-wrap [&>*]:min-h-[44px]" />
        </div>

        @if (tab() === 'adjustments') {
            <app-adjustment-inbox [status]="status()" />
        } @else {
            <app-refund-inbox [status]="status()" />
        }
    </div>`
})
export class Reversals {
    protected readonly tabs = TABS;
    protected readonly statusFilters = STATUS_FILTERS;

    protected readonly tab = signal<Tab>('adjustments');
    protected readonly status = signal<StatusFilter>('PENDING');
}
