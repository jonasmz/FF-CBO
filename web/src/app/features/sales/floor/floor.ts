import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectModule } from '@openng/optimus-ui/select';
import { TagModule } from '@openng/optimus-ui/tag';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { EmployeesApi } from '@/app/features/administration/employees/employees-api';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { fullName } from '../employee-name';
import { SalesApi } from '../sales-api';
import { FloorState, FloorTable } from './floor-state';

/** `common.unique_violation` es la respuesta a la apertura que pierde contra otra simultánea. */
const OCCUPIED_CODES = ['sales.table_occupied', 'common.unique_violation'];

const EMPLOYEE_CODES = ['employees.inactive', 'employees.not_found'];

/** Salón: mesas libres u ocupadas y venta directa (RU-05-01, RU-05-02). */
@Component({
    selector: 'app-floor',
    imports: [FormsModule, ButtonModule, MessageModule, SelectModule, TagModule, MoneyPipe, StateView],
    providers: [FloorState],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-end justify-between gap-4 mb-6">
            <h1 class="text-2xl! m-0!">Salón</h1>

            <div class="flex flex-wrap items-end gap-3">
                <div>
                    <label for="floorEmployee" class="block font-medium mb-2">Atiende (opcional)</label>
                    <p-select
                        inputId="floorEmployee"
                        [options]="employeeOptions()"
                        [ngModel]="employeeId()"
                        (ngModelChange)="employeeId.set($event)"
                        [loading]="employees.isLoading()"
                        [showClear]="true"
                        placeholder="Sin asignar"
                        emptyMessage="No hay empleados activos."
                        appendTo="body"
                        styleClass="w-64 min-h-[44px] items-center"
                    />
                </div>
                @if (employees.error()) {
                    <p-button label="Reintentar empleados" icon="pi pi-refresh" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" (onClick)="employees.reload()" />
                }
                <p-button label="Venta directa" icon="pi pi-plus" styleClass="min-h-[44px]" [loading]="opening() === 'direct'" [disabled]="opening() !== null || !floor.tables()" (onClick)="openDirect()" />
            </div>
        </div>

        @if (floor.tables() && floor.error(); as failure) {
            <p-message severity="warn" role="alert" styleClass="mb-4">No se pudo actualizar el salón. {{ failure.message }}</p-message>
        }

        <app-state-view [loading]="!floor.tables()" [error]="floor.tables() ? null : floor.error()" [empty]="floor.tables()?.length === 0" emptyMessage="No hay mesas activas." (retry)="floor.reset()">
            <ul class="grid grid-cols-2 md:grid-cols-3 xl:grid-cols-4 gap-4 list-none p-0 m-0">
                @for (table of floor.tables(); track table.tableId) {
                    <li>
                        <button
                            type="button"
                            class="w-full h-full min-h-[10rem] flex flex-col items-start gap-2 p-4 text-left rounded-xl border-2 cursor-pointer text-color disabled:cursor-wait disabled:opacity-60"
                            [class]="table.isOccupied ? 'border-primary bg-primary-50 dark:bg-primary-950' : 'border-surface bg-transparent hover:bg-emphasis'"
                            [disabled]="opening() !== null"
                            [attr.aria-busy]="opening() === table.tableId"
                            (click)="select(table)"
                        >
                            <span class="flex w-full flex-wrap items-center justify-between gap-2">
                                <span class="text-2xl font-semibold">Mesa {{ table.tableNumber }}</span>
                                <p-tag [value]="table.isOccupied ? 'Ocupada' : 'Libre'" [severity]="table.isOccupied ? 'warn' : 'success'" />
                            </span>
                            @if (table.name) {
                                <span class="break-words">{{ table.name }}</span>
                            }
                            <span class="text-muted-color"><i class="pi pi-users mr-2" aria-hidden="true"></i>{{ table.capacity }} {{ table.capacity === 1 ? 'persona' : 'personas' }}</span>
                            @if (!table.isActive) {
                                <p-tag value="Inactiva" severity="secondary" />
                            }
                            @if (table.sale; as sale) {
                                <span class="mt-auto flex w-full flex-col">
                                    <span class="flex flex-wrap justify-between gap-x-2"
                                        ><span>Total</span><span class="font-medium">{{ sale.totalAmount | money }}</span></span
                                    >
                                    <span class="flex flex-wrap justify-between gap-x-2"
                                        ><span>Saldo</span><span class="font-medium">{{ sale.balanceAmount | money }}</span></span
                                    >
                                </span>
                            }
                        </button>
                    </li>
                }
            </ul>
        </app-state-view>
    </div>`
})
export class Floor {
    private readonly api = inject(SalesApi);
    private readonly employeesApi = inject(EmployeesApi);
    private readonly notifier = inject(Notifier);
    private readonly router = inject(Router);
    private readonly destroyRef = inject(DestroyRef);

    protected readonly floor = inject(FloorState);

    protected readonly employees = rxResource({ stream: () => this.employeesApi.all() });

    /** ADMIN recibe también los inactivos, que no se pueden asignar. */
    protected readonly employeeOptions = computed(() =>
        this.employees.hasValue()
            ? this.employees
                  .value()
                  .filter((employee) => employee.isActive)
                  .map((employee) => ({ label: fullName(employee), value: employee.id }))
            : []
    );

    protected readonly employeeId = signal<number | null>(null);

    /** La apertura en curso: una mesa o la venta directa (RU-G-04). */
    protected readonly opening = signal<number | 'direct' | null>(null);

    protected select(table: FloorTable): void {
        if (this.opening() !== null) {
            return;
        }

        if (table.openSaleId !== null) {
            this.show(table.openSaleId);
        } else {
            this.open(table.tableId);
        }
    }

    protected openDirect(): void {
        if (this.opening() === null) {
            this.open(null);
        }
    }

    private open(tableId: number | null): void {
        this.opening.set(tableId ?? 'direct');

        this.api
            .open({ saleType: tableId === null ? 'DIRECT' : 'TABLE', tableId, employeeId: this.employeeId() })
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (sale) => this.show(sale.id),
                error: (error: ApiError) => this.recover(error, tableId)
            });
    }

    private recover(error: ApiError, tableId: number | null): void {
        if (tableId !== null && OCCUPIED_CODES.includes(error.code)) {
            this.openExisting(tableId);
            return;
        }

        this.opening.set(null);

        if (error.isUnavailable) {
            // El aviso ya lo mostró el interceptor.
            this.floor.reset();
            return;
        }

        this.notifier.warn('No se abrió la venta', error.message);

        if (EMPLOYEE_CODES.includes(error.code)) {
            this.employeeId.set(null);
            this.employees.reload();
        }

        this.floor.reload();
    }

    /** Otra persona ocupó la mesa antes: se avisa y se abre su venta (RU-05-01). */
    private openExisting(tableId: number): void {
        this.api
            .occupancy()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (tables) => {
                    const saleId = tables.find((table) => table.tableId === tableId)?.openSaleId;

                    if (saleId) {
                        this.notifier.warn('La mesa ya estaba ocupada', 'Se abre la venta existente.');
                        this.show(saleId);
                    } else {
                        this.opening.set(null);
                        this.notifier.warn('La mesa cambió', 'Revise el salón e intente nuevamente.');
                        this.floor.reload();
                    }
                },
                error: () => {
                    this.opening.set(null);
                    this.floor.reset();
                }
            });
    }

    private show(saleId: number): void {
        void this.router.navigate(['/sales', saleId]);
    }
}
