import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { forkJoin, map } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { EmployeesApi } from '@/app/features/administration/employees/employees-api';
import { CategoriesApi } from '@/app/features/catalog/categories/categories-api';
import { MenuItem, MenuItemsApi } from '@/app/features/catalog/menu-items/menu-items-api';
import { PaymentMethodsApi } from '@/app/features/catalog/payment-methods/payment-methods-api';
import { TablesApi } from '@/app/features/catalog/tables/tables-api';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { employeeName } from '../employee-name';
import { Sale, SaleDiscount, SaleItem, SaleStatus } from '../sales-api';
import { DiscountDialog } from './discount-dialog';
import { LineDialog } from './line-dialog';
import { PaymentDialog } from './payment-dialog';
import { ProductSelector } from './product-selector';
import { SaleAccount } from './sale-account';
import { SaleDetailsDialog } from './sale-details-dialog';
import { SaleStore } from './sale-store';

const STATUSES: Record<SaleStatus, { label: string; severity: 'info' | 'success' | 'secondary' }> = {
    OPEN: { label: 'Abierta', severity: 'info' },
    COMPLETED: { label: 'Completada', severity: 'success' },
    CANCELLED: { label: 'Cancelada', severity: 'secondary' }
};

type Tab = 'products' | 'account';

/**
 * Venta: productos y cuenta en dos columnas o, en tablet vertical, en dos pestañas, con el total siempre
 * visible. Una venta completada o cancelada se muestra sin edición (RU-05-13).
 */
@Component({
    selector: 'app-sale',
    imports: [RouterLink, ButtonModule, TagModule, DateTimePipe, MoneyPipe, StateView, DiscountDialog, LineDialog, PaymentDialog, ProductSelector, SaleAccount, SaleDetailsDialog],
    providers: [SaleStore],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-state-view [loading]="!store.error() && (!store.sale() || (lookups.isLoading() && !lookups.hasValue()))" [error]="store.error() ?? lookups.error()" (retry)="retry()">
            @if (store.sale(); as sale) {
                @if (lookups.hasValue()) {
                    @let editable = sale.status === 'OPEN';

                    <div class="card mb-4!">
                        <div class="flex flex-wrap items-center justify-between gap-4">
                            <div class="flex flex-wrap items-center gap-3">
                                <h1 class="text-2xl! m-0!">{{ title() }}</h1>
                                <p-tag [value]="statuses[sale.status].label" [severity]="statuses[sale.status].severity" />
                            </div>
                            <div class="flex flex-wrap gap-2">
                                <p-button label="Salón" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" routerLink="/floor" />
                                @if (editable) {
                                    <p-button label="Datos de la venta" icon="pi pi-pencil" [outlined]="true" styleClass="min-h-[44px]" [disabled]="store.busy()" (onClick)="editingDetails.set(sale)" />
                                }
                            </div>
                        </div>
                        <p class="text-muted-color mt-3 mb-0">Venta #{{ sale.id }} · Apertura {{ sale.openedAt | dateTime }} · Atiende: {{ employee() }}</p>
                        @if (sale.notes) {
                            <p class="break-words whitespace-pre-line mt-2 mb-0">{{ sale.notes }}</p>
                        }
                        @if (sale.cancellationReason) {
                            <p class="break-words mt-2 mb-0">Motivo de cancelación: {{ sale.cancellationReason }}</p>
                        }
                    </div>

                    @if (editable) {
                        <div class="flex gap-2 mb-4 lg:hidden" role="group" aria-label="Vista de la venta">
                            <p-button label="Productos" class="flex-1" styleClass="w-full min-h-[44px]" [outlined]="tab() !== 'products'" [ariaPressed]="tab() === 'products'" (onClick)="tab.set('products')" />
                            <p-button [label]="'Cuenta (' + sale.items.length + ')'" class="flex-1" styleClass="w-full min-h-[44px]" [outlined]="tab() !== 'account'" [ariaPressed]="tab() === 'account'" (onClick)="tab.set('account')" />
                        </div>
                    }

                    <div class="grid grid-cols-1 gap-4 items-start" [class]="editable ? 'lg:grid-cols-[3fr_2fr]' : 'max-w-3xl'">
                        @if (editable) {
                            <section class="card mb-0! lg:block" [class.hidden]="tab() !== 'products'" aria-label="Productos">
                                <app-state-view [loading]="!catalog.hasValue() && catalog.isLoading()" [error]="catalog.error()" (retry)="catalog.reload()">
                                    @if (catalog.hasValue()) {
                                        <app-product-selector [products]="catalog.value().products" [categories]="catalog.value().categories" (picked)="add($event)" />
                                    }
                                </app-state-view>
                            </section>
                        }
                        <section class="card mb-0! lg:block" [class.hidden]="editable && tab() !== 'account'" aria-label="Cuenta">
                            <app-sale-account
                                [sale]="sale"
                                [editable]="editable"
                                [paymentMethods]="lookups.value().paymentMethods"
                                (edit)="editingLine.set({ item: $event, version: sale.version })"
                                (remove)="remove($event)"
                                (addDiscount)="discounting.set(true)"
                                (removeDiscount)="removeDiscount($event)"
                            />
                        </section>
                    </div>

                    <div class="card sticky bottom-0 z-10 mt-4 mb-0! py-3! flex flex-wrap items-center justify-between gap-x-6 gap-y-2 border-t-2 border-primary shadow-lg">
                        <dl class="m-0 flex flex-1 flex-wrap items-baseline justify-between gap-x-6 gap-y-1" aria-live="polite">
                            <div class="flex items-baseline gap-2">
                                <dt class="text-xl">Total</dt>
                                <dd class="m-0 text-2xl font-semibold whitespace-nowrap">{{ sale.totalAmount | money }}</dd>
                            </div>
                            <div class="flex items-baseline gap-2">
                                <dt class="text-muted-color">Cobrado</dt>
                                <dd class="m-0 text-xl whitespace-nowrap">{{ sale.paidAmount | money }}</dd>
                            </div>
                            <div class="flex items-baseline gap-2">
                                <dt class="text-muted-color">Saldo</dt>
                                <dd class="m-0 text-xl font-medium whitespace-nowrap">{{ sale.balanceAmount | money }}</dd>
                            </div>
                        </dl>
                        @if (sale.status !== 'CANCELLED' && sale.balanceAmount > 0) {
                            <p-button label="Cobrar" icon="pi pi-wallet" styleClass="min-h-[44px]" [disabled]="store.busy()" (onClick)="paying.set(true)" />
                        }
                    </div>
                }
            }
        </app-state-view>

        <!-- Fuera del bloque de la venta: una relectura no debe descartar un guardado en curso. -->
        @if (editingLine(); as editing) {
            <app-line-dialog [item]="editing.item" [version]="editing.version" (closed)="editingLine.set(null)" />
        }
        @if (editingDetails(); as sale) {
            <app-sale-details-dialog [sale]="sale" [employees]="lookups.hasValue() ? lookups.value().employees : []" (employeeRejected)="lookups.reload()" (closed)="editingDetails.set(null)" />
        }
        @if (discounting()) {
            <app-discount-dialog (closed)="discounting.set(false)" />
        }
        @if (paying()) {
            <app-payment-dialog [methods]="lookups.hasValue() ? lookups.value().paymentMethods : []" (methodRejected)="lookups.reload()" (closed)="paying.set(false)" />
        }`
})
export class SaleScreen {
    private readonly employeesApi = inject(EmployeesApi);
    private readonly tablesApi = inject(TablesApi);
    private readonly menuItemsApi = inject(MenuItemsApi);
    private readonly categoriesApi = inject(CategoriesApi);
    private readonly paymentMethodsApi = inject(PaymentMethodsApi);
    private readonly notifier = inject(Notifier);

    protected readonly store = inject(SaleStore);

    protected readonly statuses = STATUSES;

    protected readonly tab = signal<Tab>('products');

    protected readonly editingLine = signal<{ item: SaleItem; version: string } | null>(null);

    protected readonly editingDetails = signal<Sale | null>(null);

    protected readonly discounting = signal(false);

    protected readonly paying = signal(false);

    /** Para nombrar la mesa, el empleado y los medios de pago, y para cobrar. */
    protected readonly lookups = rxResource({ stream: () => forkJoin({ tables: this.tablesApi.all(), employees: this.employeesApi.all(), paymentMethods: this.paymentMethodsApi.all() }) });

    /** El catálogo completo, leído al entrar. */
    protected readonly catalog = rxResource({ stream: () => forkJoin({ products: this.menuItemsApi.offered(), categories: this.categoriesApi.all() }) });

    protected readonly title = computed(() => {
        const sale = this.store.sale();

        if (sale?.saleType === 'DIRECT') {
            return 'Venta directa';
        }

        const table = this.lookups.hasValue() ? this.lookups.value().tables.find((candidate) => candidate.id === sale?.tableId) : undefined;

        return table ? `Mesa ${table.tableNumber}` : 'Venta de mesa';
    });

    protected readonly employee = computed(() => {
        const id = this.store.sale()?.employeeId ?? null;

        return id === null || !this.lookups.hasValue() ? 'Sin asignar' : employeeName(this.lookups.value().employees, id);
    });

    constructor() {
        inject(ActivatedRoute)
            .paramMap.pipe(
                map((params) => Number(params.get('id'))),
                takeUntilDestroyed()
            )
            .subscribe((id) => {
                this.editingLine.set(null);
                this.editingDetails.set(null);
                this.discounting.set(false);
                this.paying.set(false);
                this.tab.set('products');
                this.store.load(id);
            });
    }

    protected retry(): void {
        if (this.store.error()) {
            this.store.retry();
        }

        if (this.lookups.error()) {
            this.lookups.reload();
        }
    }

    // Sin cortar la suscripción al salir: el rechazo de lo que quedó en cola se avisa igual.
    protected add(product: MenuItem): void {
        this.store.addItem(product.id).subscribe({
            error: (error: ApiError) => {
                this.report(`No se agregó ${product.name}`, error);

                if (error.code === 'sales.product_not_offered') {
                    this.catalog.reload();
                }
            }
        });
    }

    protected remove(item: SaleItem): void {
        this.store.removeItem(item.id).subscribe({ error: (error: ApiError) => this.report(`No se quitó ${item.itemName}`, error) });
    }

    protected removeDiscount(discount: SaleDiscount): void {
        this.store.removeDiscount(discount.discountId).subscribe({ error: (error: ApiError) => this.report(`No se quitó ${discount.name}`, error) });
    }

    /** La falta de respuesta y el cambio de versión ya los avisó el interceptor. */
    private report(summary: string, error: ApiError): void {
        if (!error.isUnavailable && !error.isModifiedConflict) {
            this.notifier.warn(summary, error.message);
        }
    }
}
