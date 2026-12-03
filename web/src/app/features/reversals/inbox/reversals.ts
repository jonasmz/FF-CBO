import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { SelectButtonModule } from '@openng/optimus-ui/selectbutton';
import { FilterReset } from '@/app/shared/saved-filters/filter-reset';
import { FILTER_VIEWS, clearedFilters, keepFilters } from '@/app/shared/saved-filters/saved-filters';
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

/** Solicitudes de ajustes y de reintegros, que empiezan por las pendientes. La pestaña y el estado viven en la URL. */
@Component({
    selector: 'app-reversals',
    imports: [FormsModule, SelectButtonModule, AdjustmentInbox, RefundInbox, FilterReset],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Anulaciones y reintegros</h1>
            <app-filter-reset [active]="hasFilters()" (reset)="resetFilters()" />
        </div>

        <div class="flex flex-wrap justify-between gap-4 mb-4">
            <p-selectbutton [ngModel]="tab()" (ngModelChange)="select({ tab: $event })" [options]="tabs" optionLabel="label" optionValue="value" [allowEmpty]="false" ariaLabel="Tipo de solicitud" class="inline-flex! [&>*]:min-h-[44px]" />
            <p-selectbutton
                [ngModel]="status()"
                (ngModelChange)="select({ status: $event })"
                [options]="statusFilters"
                optionLabel="label"
                optionValue="value"
                [allowEmpty]="false"
                ariaLabel="Estado"
                class="inline-flex! flex-wrap [&>*]:min-h-[44px]"
            />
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

    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });

    // Un valor de la URL que no sirve se ignora.
    protected readonly tab = computed(() => TABS.find((tab) => tab.value === this.params().get('tab'))?.value ?? 'adjustments');
    protected readonly status = computed(() => STATUS_FILTERS.find((filter) => filter.value === this.params().get('status'))?.value ?? 'PENDING');

    protected readonly hasFilters = computed(() => this.tab() !== 'adjustments' || this.status() !== 'PENDING');

    constructor() {
        keepFilters('reversals');
    }

    protected resetFilters(): void {
        this.router.navigate([], { relativeTo: this.route, queryParams: clearedFilters(FILTER_VIEWS.reversals), replaceUrl: true });
    }

    protected select(queryParams: { tab?: Tab; status?: StatusFilter }): void {
        this.router.navigate([], { relativeTo: this.route, queryParams, queryParamsHandling: 'merge', replaceUrl: true });
    }
}
