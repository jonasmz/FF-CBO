import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { SelectModule } from '@openng/optimus-ui/select';
import { TagModule } from '@openng/optimus-ui/tag';
import { forkJoin } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { EmployeesApi } from '@/app/features/administration/employees/employees-api';
import { PaymentMethodsApi } from '@/app/features/catalog/payment-methods/payment-methods-api';
import { SALE_STATUSES } from '@/app/features/sales/sale-status';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateView } from '@/app/shared/state-view/state-view';
import { ReportFilterState } from './report-filter-state';
import { ReportFilters } from './report-filters';
import { rangeFileName } from './report-range';
import { ReportsApi, SalePaymentsEntry, SalesPaymentsFilter } from './reports-api';

/** Ventas del período con sus cobros: tabla paginada en el servidor, filtros en la URL y descarga Excel/PDF. Solo ADMIN. */
@Component({
    selector: 'app-sales-payments',
    imports: [ReactiveFormsModule, RouterLink, ButtonModule, SelectModule, TagModule, DateTimePipe, MoneyPipe, PagedTable, StateView, ReportFilters],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Ventas y cobros</h1>
            <a routerLink=".." queryParamsHandling="preserve" class="underline">Volver al resumen</a>
        </div>

        <app-report-filters>
            <p-button label="Excel" icon="pi pi-file-excel" styleClass="min-h-[44px]" [disabled]="!state.range() || !!downloading()" [loading]="downloading() === 'xlsx'" (onClick)="download('xlsx')" />
            <p-button label="PDF" icon="pi pi-file-pdf" severity="secondary" styleClass="min-h-[44px]" [disabled]="!state.range() || !!downloading()" [loading]="downloading() === 'pdf'" (onClick)="download('pdf')" />
        </app-report-filters>

        <app-state-view [loading]="!lookups.hasValue()" [error]="lookups.error()" (retry)="lookups.reload()">
            <form [formGroup]="filters" class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 mb-4" role="search" (submit)="$event.preventDefault()">
                <div>
                    <label for="spStatus" class="block font-medium mb-2">Estado</label>
                    <p-select inputId="spStatus" formControlName="status" [options]="statusOptions" placeholder="Todos" [showClear]="true" styleClass="w-full min-h-[44px] items-center" />
                </div>
                <div>
                    <label for="spMethod" class="block font-medium mb-2">Medio de pago</label>
                    <p-select inputId="spMethod" formControlName="method" [options]="methodOptions()" placeholder="Todos" emptyMessage="No hay medios de pago." [showClear]="true" styleClass="w-full min-h-[44px] items-center" />
                </div>
                <div>
                    <label for="spEmployee" class="block font-medium mb-2">Atiende</label>
                    <p-select inputId="spEmployee" formControlName="employee" [options]="employeeOptions()" placeholder="Todos" emptyMessage="No hay empleados." [showClear]="true" styleClass="w-full min-h-[44px] items-center" />
                </div>
                <label class="flex items-center gap-2 min-h-[44px] cursor-pointer self-end">
                    <input type="checkbox" class="w-5 h-5" formControlName="withDebt" />
                    Solo ventas con deuda
                </label>
            </form>

            @if (state.range()) {
                <app-paged-table [source]="source()" emptyMessage="No hay ventas ni cobros en el período.">
                    <ng-template #columns>
                        <tr>
                            <th>Venta</th>
                            <th>Estado</th>
                            <th class="hidden! lg:table-cell!">Atiende</th>
                            <th>Fecha</th>
                            <th class="text-right!">Total</th>
                            <th class="text-right!">Cobrado</th>
                            <th class="text-right!">Saldo</th>
                            <th class="text-right!">Cobros</th>
                        </tr>
                    </ng-template>
                    <ng-template #row let-sale>
                        <tr>
                            <td>
                                <a [routerLink]="['/sales', sale.id]" class="underline whitespace-nowrap">#{{ sale.number }}</a>
                                <small class="block mt-1 text-muted-color">{{ sale.saleType === 'DIRECT' ? 'Venta directa' : 'Mesa ' + (sale.tableNumber ?? '—') }}</small>
                            </td>
                            <td>
                                <div class="flex flex-wrap gap-1">
                                    <p-tag [value]="status(sale).label" [severity]="status(sale).severity" />
                                    @if (sale.hasDebt) {
                                        <p-tag value="Con deuda" severity="danger" />
                                    }
                                </div>
                            </td>
                            <td class="hidden! lg:table-cell!">{{ sale.employeeName ?? '—' }}</td>
                            <td>{{ sale.date | dateTime }}</td>
                            <td class="text-right! whitespace-nowrap">{{ sale.totalAmount | money }}</td>
                            <td class="text-right! whitespace-nowrap">{{ sale.paidAmount - sale.refundedAmount | money }}</td>
                            <td class="text-right! whitespace-nowrap font-medium">{{ sale.balanceAmount | money }}</td>
                            <td>
                                <div class="flex justify-end">
                                    <p-button
                                        [label]="'' + sale.payments.length"
                                        [icon]="isOpen(sale) ? 'pi pi-chevron-up' : 'pi pi-chevron-down'"
                                        [text]="true"
                                        styleClass="min-h-[44px] min-w-[44px]"
                                        [ariaLabel]="(isOpen(sale) ? 'Ocultar' : 'Mostrar') + ' los cobros de la venta ' + sale.number"
                                        [attr.aria-expanded]="isOpen(sale)"
                                        (onClick)="toggle(sale)"
                                    />
                                </div>
                            </td>
                        </tr>
                        @if (isOpen(sale)) {
                            <tr>
                                <td colspan="8" class="bg-surface-50 dark:bg-surface-800">
                                    @if (sale.payments.length === 0) {
                                        <span class="text-muted-color">Esta venta no tiene cobros.</span>
                                    } @else {
                                        <ul class="list-none m-0 p-0 flex flex-col gap-2">
                                            @for (payment of sale.payments; track payment.id) {
                                                <li class="flex flex-wrap items-center gap-x-4 gap-y-1">
                                                    <span class="font-medium">Cobro {{ payment.id }}</span>
                                                    <p-button icon="pi pi-copy" [text]="true" [rounded]="true" size="small" styleClass="min-h-[44px] min-w-[44px]" [ariaLabel]="'Copiar el id del cobro ' + payment.id" title="Copiar id" (onClick)="copy(payment.id)" />
                                                    <span>{{ payment.paidAt | dateTime }}</span>
                                                    <span>{{ payment.paymentMethodName }}</span>
                                                    <span class="font-medium">{{ payment.amount | money }}</span>
                                                    @if (payment.reference) {
                                                        <span class="text-muted-color">Ref. {{ payment.reference }}</span>
                                                    }
                                                    <span class="text-muted-color">{{ payment.userName }} · caja {{ payment.cashRegisterSessionId }}</span>
                                                </li>
                                            }
                                        </ul>
                                    }
                                </td>
                            </tr>
                        }
                    </ng-template>
                </app-paged-table>
            }
        </app-state-view>
    </div>`
})
export class SalesPayments {
    private readonly api = inject(ReportsApi);
    private readonly employeesApi = inject(EmployeesApi);
    private readonly methodsApi = inject(PaymentMethodsApi);
    private readonly notifier = inject(Notifier);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    protected readonly state = inject(ReportFilterState);
    protected readonly downloading = signal<'xlsx' | 'pdf' | null>(null);
    private readonly opened = signal<ReadonlySet<number>>(new Set());

    protected readonly lookups = rxResource({ stream: () => forkJoin({ employees: this.employeesApi.all(), methods: this.methodsApi.all() }) });

    protected readonly statusOptions = Object.entries(SALE_STATUSES).map(([value, { label }]) => ({ value, label }));
    protected readonly methodOptions = computed(() => (this.lookups.hasValue() ? this.lookups.value().methods.map((m) => ({ value: m.id, label: m.name })) : []));
    protected readonly employeeOptions = computed(() => (this.lookups.hasValue() ? this.lookups.value().employees.map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}`.trim() })) : []));

    private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });
    private readonly filter = computed(() => readFilter(this.params()), { equal: sameFilter });

    protected readonly filters = new FormGroup({
        status: new FormControl<string | null>(null),
        method: new FormControl<number | null>(null),
        employee: new FormControl<number | null>(null),
        withDebt: new FormControl(false, { nonNullable: true })
    });

    protected readonly source = computed(() => {
        const range = this.state.range();
        const filter = this.filter();

        return (request: PageRequest) => this.api.salesPayments(range ?? { from: '', to: '' }, filter, request);
    });

    constructor() {
        this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
            const { status, paymentMethodId, employeeId, withDebt } = readFilter(params);

            this.filters.setValue({ status, method: paymentMethodId, employee: employeeId, withDebt }, { emitEvent: false });
        });

        this.filters.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
            const { status, method, employee, withDebt } = this.filters.getRawValue();

            void this.router.navigate([], {
                relativeTo: this.route,
                queryParams: { status, method, employee, withDebt: withDebt ? 'true' : null },
                queryParamsHandling: 'merge',
                replaceUrl: true
            });
        });
    }

    protected status(sale: SalePaymentsEntry) {
        return SALE_STATUSES[sale.status];
    }

    protected isOpen(sale: SalePaymentsEntry): boolean {
        return this.opened().has(sale.id);
    }

    protected toggle(sale: SalePaymentsEntry): void {
        this.opened.update((current) => {
            const next = new Set(current);

            if (!next.delete(sale.id)) {
                next.add(sale.id);
            }

            return next;
        });
    }

    protected copy(id: number): void {
        navigator.clipboard.writeText(String(id)).then(
            () => this.notifier.success('Id copiado', `Cobro ${id}`),
            () => this.notifier.warn('No se pudo copiar', 'Seleccione el número y cópielo a mano.')
        );
    }

    protected download(format: 'xlsx' | 'pdf'): void {
        const range = this.state.range();

        if (!range) {
            return;
        }

        this.downloading.set(format);
        this.api.exportSalesPayments(range, this.filter(), format).subscribe({
            next: (blob) => {
                const link = document.createElement('a');

                link.href = URL.createObjectURL(blob);
                link.download = `ventas-y-cobros-${rangeFileName(range)}.${format}`;
                link.click();
                URL.revokeObjectURL(link.href);
                this.downloading.set(null);
            },
            error: (error: ApiError) => {
                this.downloading.set(null);

                if (error.code === 'reports.too_large') {
                    this.notifier.warn('El informe es demasiado grande', 'Supera el máximo de 20 000 ventas. Acote el rango de fechas o agregue filtros.');
                } else {
                    this.notifier.error('No se pudo descargar el informe', error.message);
                }
            }
        });
    }
}

function readFilter(params: ParamMap): SalesPaymentsFilter & { withDebt: boolean } {
    const id = (name: string) => {
        const value = Number(params.get(name));

        return Number.isSafeInteger(value) && value > 0 ? value : null;
    };
    const status = params.get('status');

    return {
        status: status && Object.hasOwn(SALE_STATUSES, status) ? status : null,
        withDebt: params.get('withDebt') === 'true',
        paymentMethodId: id('method'),
        employeeId: id('employee')
    };
}

function sameFilter(a: SalesPaymentsFilter, b: SalesPaymentsFilter): boolean {
    return a.status === b.status && a.withDebt === b.withDebt && a.paymentMethodId === b.paymentMethodId && a.employeeId === b.employeeId;
}

