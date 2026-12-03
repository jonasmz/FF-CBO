import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { SelectModule } from '@openng/optimus-ui/select';
import { TagModule } from '@openng/optimus-ui/tag';
import { forkJoin } from 'rxjs';
import { PageRequest } from '@/app/core/api/page';
import { AppSettings } from '@/app/core/settings/app-settings';
import { EmployeesApi } from '@/app/features/administration/employees/employees-api';
import { TablesApi } from '@/app/features/catalog/tables/tables-api';
import { startOfDayIn } from '@/app/shared/format/format';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { FilterReset } from '@/app/shared/saved-filters/filter-reset';
import { FILTER_VIEWS, clearedFilters, keepFilters } from '@/app/shared/saved-filters/saved-filters';
import { StateView } from '@/app/shared/state-view/state-view';
import { employeeName } from '../employee-name';
import { hasDebt, SALE_STATUSES } from '../sale-status';
import { SaleStatus, SaleSummary, SalesApi } from '../sales-api';

/** Los filtros como viven en la URL; las fechas son `yyyy-MM-dd`, ambas inclusive. */
interface ListFilter {
    status: StatusFilter | null;
    table: number | null;
    employee: number | null;
    from: string | null;
    to: string | null;
}

/** Los estados y, aparte, las completadas con saldo pendiente. */
type StatusFilter = SaleStatus | 'DEBT' | 'COURTESY';

/** Solo años de cuatro cifras desde 2000: los anteriores aparecen mientras se escribe el año. */
const DATE = /^2\d{3}-\d{2}-\d{2}$/;

/** Ventas de todos los estados, con filtros en la URL y acceso al detalle. */
@Component({
    selector: 'app-sales-list',
    imports: [ReactiveFormsModule, RouterLink, ButtonModule, InputTextModule, SelectModule, TagModule, DateTimePipe, MoneyPipe, PagedTable, StateView, FilterReset],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Ventas</h1>
            <app-filter-reset [active]="hasFilters()" (reset)="resetFilters()" />
        </div>

        <app-state-view [loading]="!lookups.hasValue()" [error]="lookups.error()" (retry)="lookups.reload()">
            <form [formGroup]="filters" class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 xl:grid-cols-5 gap-4 mb-4" role="search" (submit)="$event.preventDefault()">
                <div>
                    <label for="saleStatus" class="block font-medium mb-2">Estado</label>
                    <p-select inputId="saleStatus" formControlName="status" [options]="statusOptions" placeholder="Todos" [showClear]="true" styleClass="w-full min-h-[44px] items-center" />
                </div>
                <div>
                    <label for="saleTable" class="block font-medium mb-2">Mesa</label>
                    <p-select inputId="saleTable" formControlName="table" [options]="tableOptions()" placeholder="Todas" emptyMessage="No hay mesas." [showClear]="true" styleClass="w-full min-h-[44px] items-center" />
                </div>
                <div>
                    <label for="saleEmployeeFilter" class="block font-medium mb-2">Atiende</label>
                    <p-select inputId="saleEmployeeFilter" formControlName="employee" [options]="employeeOptions()" placeholder="Todos" emptyMessage="No hay empleados." [showClear]="true" styleClass="w-full min-h-[44px] items-center" />
                </div>
                <div>
                    <label for="saleFrom" class="block font-medium mb-2">Desde</label>
                    <input pInputText type="date" id="saleFrom" formControlName="from" class="w-full min-h-[44px]" />
                </div>
                <div>
                    <label for="saleTo" class="block font-medium mb-2">Hasta</label>
                    <input pInputText type="date" id="saleTo" formControlName="to" class="w-full min-h-[44px]" />
                </div>
            </form>

            <app-paged-table [source]="source()" emptyMessage="No hay ventas para mostrar.">
                <ng-template #columns>
                    <tr>
                        <th>Venta</th>
                        <th>Estado</th>
                        <th class="hidden! lg:table-cell!">Atiende</th>
                        <th>Apertura</th>
                        <th class="text-right!">Total</th>
                        <th class="text-right!">Saldo</th>
                        <th class="text-right!">Detalle</th>
                    </tr>
                </ng-template>
                <ng-template #row let-sale>
                    <tr>
                        <td>
                            <span class="whitespace-nowrap">{{ saleName(sale) }}</span>
                            <small class="block mt-1 text-muted-color">#{{ sale.id }}</small>
                            @if (sale.employeeId !== null) {
                                <small class="block mt-1 text-muted-color lg:hidden">{{ attendant(sale) }}</small>
                            }
                        </td>
                        <td>
                            <div class="flex flex-wrap gap-1">
                                <p-tag [value]="status(sale).label" [severity]="status(sale).severity" />
                                @if (hasDebt(sale)) {
                                    <p-tag value="Con deuda" severity="danger" />
                                }
                            </div>
                        </td>
                        <td class="hidden! lg:table-cell!">{{ attendant(sale) }}</td>
                        <td>{{ sale.openedAt | dateTime }}</td>
                        <td class="text-right! whitespace-nowrap">{{ sale.totalAmount | money }}</td>
                        <td class="text-right! whitespace-nowrap font-medium">{{ sale.balanceAmount | money }}</td>
                        <td>
                            <div class="flex justify-end">
                                <p-button [attr.tabindex]="-1" icon="pi pi-eye" [text]="true" [rounded]="true" styleClass="min-h-[44px] min-w-[44px]" [ariaLabel]="'Ver la venta ' + sale.id" title="Ver detalle" [routerLink]="['/sales', sale.id]" />
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </app-state-view>
    </div>`
})
export class SalesList {
    private readonly api = inject(SalesApi);
    private readonly employeesApi = inject(EmployeesApi);
    private readonly tablesApi = inject(TablesApi);
    private readonly settings = inject(AppSettings);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    protected readonly lookups = rxResource({ stream: () => forkJoin({ tables: this.tablesApi.all(), employees: this.employeesApi.all() }) });

    protected readonly statusOptions = [...Object.entries(SALE_STATUSES).map(([value, { label }]) => ({ value, label })), { value: 'DEBT', label: 'Con deuda' }, { value: 'COURTESY', label: 'Cortesías' }];

    /** Incluidas las inactivas, que pueden tener ventas anteriores. */
    protected readonly tableOptions = computed(() => (this.lookups.hasValue() ? this.lookups.value().tables.map((table) => ({ value: table.id, label: `Mesa ${table.tableNumber}` })) : []));

    private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });

    private readonly filter = computed(() => readFilter(this.params()), { equal: sameFilter });

    /** Con el empleado de la URL aunque la lista no lo devuelva (RU-05-14). */
    protected readonly employeeOptions = computed(() => {
        const employees = this.lookups.hasValue() ? this.lookups.value().employees : [];
        const selected = this.filter().employee;
        const ids = employees.map((employee) => employee.id);

        if (selected !== null && !ids.includes(selected)) {
            ids.push(selected);
        }

        return ids.map((id) => ({ value: id, label: employeeName(employees, id) }));
    });

    /** Los días son los de la zona del restaurante (RU-G-13). */
    protected readonly source = computed(() => {
        const { status, table, employee, from, to } = this.filter();
        const timeZone = this.settings.timeZone();
        const filter = {
            status: status === 'DEBT' || status === 'COURTESY' ? null : status,
            withDebt: status === 'DEBT' ? true : null,
            withCourtesy: status === 'COURTESY' ? true : null,
            tableId: table,
            employeeId: employee,
            from: from && startOfDayIn(timeZone, from),
            to: to && startOfDayIn(timeZone, to, 1)
        };

        return (request: PageRequest) => this.api.list(request, filter);
    });

    protected readonly hasFilters = computed(() => Object.values(this.filter()).some((value) => value !== null));

    protected readonly filters = new FormGroup({
        status: new FormControl<StatusFilter | null>(null),
        table: new FormControl<number | null>(null),
        employee: new FormControl<number | null>(null),
        from: new FormControl('', { nonNullable: true }),
        to: new FormControl('', { nonNullable: true })
    });

    constructor() {
        const { status, table, employee, from, to } = this.filters.controls;

        keepFilters('sales');

        // También al volver atrás en el navegador o al elegir de nuevo la sección en el menú.
        this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
            const filter = readFilter(params);

            status.setValue(filter.status, { emitEvent: false });
            table.setValue(filter.table, { emitEvent: false });
            employee.setValue(filter.employee, { emitEvent: false });

            // Sin reescribir lo igual, que movería el cursor mientras se escribe la fecha.
            for (const [control, date] of [
                [from, filter.from ?? ''],
                [to, filter.to ?? '']
            ] as const) {
                if (control.value !== date) {
                    control.setValue(date, { emitEvent: false });
                }
            }
        });

        this.filters.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.applyFilters());
    }

    protected saleName(sale: SaleSummary): string {
        if (sale.saleType === 'DIRECT') {
            return 'Venta directa';
        }

        const table = this.lookups.hasValue() ? this.lookups.value().tables.find((candidate) => candidate.id === sale.tableId) : undefined;

        return table ? `Mesa ${table.tableNumber}` : 'Venta de mesa';
    }

    protected readonly hasDebt = hasDebt;

    protected status(sale: SaleSummary) {
        return SALE_STATUSES[sale.status];
    }

    protected attendant(sale: SaleSummary): string {
        return sale.employeeId === null || !this.lookups.hasValue() ? '—' : employeeName(this.lookups.value().employees, sale.employeeId);
    }

    protected resetFilters(): void {
        this.router.navigate([], { relativeTo: this.route, queryParams: clearedFilters(FILTER_VIEWS.sales), replaceUrl: true });
    }

    private applyFilters(): void {
        const { status, table, employee, from, to } = this.filters.getRawValue();

        // Una fecha a medio escribir espera a estar completa.
        if ([from, to].some((date) => date !== '' && !DATE.test(date))) {
            return;
        }

        this.router.navigate([], { relativeTo: this.route, queryParams: { status, table, employee, from: from || null, to: to || null }, replaceUrl: true });
    }
}

/** Ignora los valores de la URL que no sirven como filtro. */
function readFilter(params: ParamMap): ListFilter {
    const status = params.get('status');
    const id = (name: string) => {
        const value = Number(params.get(name));

        return Number.isSafeInteger(value) && value > 0 ? value : null;
    };
    const date = (name: string) => {
        const value = params.get(name);

        return value && DATE.test(value) ? value : null;
    };

    return {
        status: status === 'DEBT' || status === 'COURTESY' || (status && Object.hasOwn(SALE_STATUSES, status)) ? (status as StatusFilter) : null,
        table: id('table'),
        employee: id('employee'),
        from: date('from'),
        to: date('to')
    };
}

function sameFilter(a: ListFilter, b: ListFilter): boolean {
    return a.status === b.status && a.table === b.table && a.employee === b.employee && a.from === b.from && a.to === b.to;
}
