import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { forkJoin, map, of, switchMap } from 'rxjs';
import { EmployeesApi } from '@/app/features/administration/employees/employees-api';
import { TablesApi } from '@/app/features/catalog/tables/tables-api';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { employeeName } from '../employee-name';
import { SaleStatus, SalesApi } from '../sales-api';

const STATUSES: Record<SaleStatus, { label: string; severity: 'info' | 'success' | 'secondary' }> = {
    OPEN: { label: 'Abierta', severity: 'info' },
    COMPLETED: { label: 'Completada', severity: 'success' },
    CANCELLED: { label: 'Cancelada', severity: 'secondary' }
};

/** Datos y totales de una venta, como los devuelve la API (RU-G-02). */
@Component({
    selector: 'app-sale',
    imports: [RouterLink, ButtonModule, TagModule, DateTimePipe, MoneyPipe, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-5xl">
        <app-state-view [loading]="details.isLoading()" [error]="details.error()" (retry)="details.reload()">
            @if (details.hasValue()) {
                @let sale = details.value().sale;

                <div class="flex flex-wrap items-center gap-3 mb-6">
                    <h1 class="text-2xl! m-0!">{{ title() }}</h1>
                    <p-tag [value]="statuses[sale.status].label" [severity]="statuses[sale.status].severity" />
                </div>
                <dl class="grid grid-cols-1 sm:grid-cols-3 gap-6 m-0">
                    <div>
                        <dt class="text-muted-color">Apertura</dt>
                        <dd class="m-0 text-xl font-medium">{{ sale.openedAt | dateTime }}</dd>
                    </div>
                    <div>
                        <dt class="text-muted-color">Atiende</dt>
                        <dd class="m-0 text-xl font-medium">{{ employee() }}</dd>
                    </div>
                    <div>
                        <dt class="text-muted-color">Venta</dt>
                        <dd class="m-0 text-xl font-medium">#{{ sale.id }}</dd>
                    </div>
                    <div>
                        <dt class="text-muted-color">Total</dt>
                        <dd class="m-0 text-xl font-medium">{{ sale.totalAmount | money }}</dd>
                    </div>
                    <div>
                        <dt class="text-muted-color">Cobrado</dt>
                        <dd class="m-0 text-xl font-medium">{{ sale.paidAmount | money }}</dd>
                    </div>
                    <div>
                        <dt class="text-muted-color">Saldo</dt>
                        <dd class="m-0 text-xl font-medium">{{ sale.balanceAmount | money }}</dd>
                    </div>
                </dl>
            }
        </app-state-view>

        <p-button label="Volver al salón" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" styleClass="min-h-[44px] mt-6" routerLink="/floor" />
    </div>`
})
export class SaleScreen {
    private readonly api = inject(SalesApi);
    private readonly employeesApi = inject(EmployeesApi);
    private readonly tablesApi = inject(TablesApi);

    private readonly id = toSignal(inject(ActivatedRoute).paramMap.pipe(map((params) => Number(params.get('id')))), { requireSync: true });

    protected readonly statuses = STATUSES;

    protected readonly details = rxResource({
        params: () => this.id(),
        stream: ({ params: id }) =>
            this.api.get(id).pipe(
                switchMap((sale) =>
                    forkJoin({
                        sale: of(sale),
                        tables: sale.tableId === null ? of([]) : this.tablesApi.all(),
                        employees: sale.employeeId === null ? of([]) : this.employeesApi.all()
                    })
                )
            )
    });

    protected readonly title = computed(() => {
        const { sale, tables } = this.details.value()!;

        if (sale.saleType === 'DIRECT') {
            return 'Venta directa';
        }

        const table = tables.find((candidate) => candidate.id === sale.tableId);

        return table ? `Mesa ${table.tableNumber}` : 'Venta de mesa';
    });

    protected readonly employee = computed(() => {
        const { sale, employees } = this.details.value()!;

        return sale.employeeId === null ? 'Sin asignar' : employeeName(employees, sale.employeeId);
    });
}
