import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { forkJoin, map } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { CashState } from '@/app/core/cash/cash-state';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { EmployeesApi } from '@/app/features/administration/employees/employees-api';
import { CategoriesApi } from '@/app/features/catalog/categories/categories-api';
import { Combo, CombosApi } from '@/app/features/catalog/combos/combos-api';
import { MenuItem, MenuItemsApi } from '@/app/features/catalog/menu-items/menu-items-api';
import { PaymentMethodsApi } from '@/app/features/catalog/payment-methods/payment-methods-api';
import { TicketDialog, TicketSource } from '@/app/features/printing/ticket-dialog';
import { TablesApi } from '@/app/features/catalog/tables/tables-api';
import { Confirm } from '@/app/shared/confirm/confirm';
import { formatMoney } from '@/app/shared/format/format';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { employeeName } from '../employee-name';
import { SALE_STATUSES } from '../sale-status';
import { Sale, SaleCombo, SaleDiscount, SaleItem } from '../sales-api';
import { AdjustmentDialog } from './adjustment-dialog';
import { CancelDialog } from './cancel-dialog';
import { DiscountDialog } from './discount-dialog';
import { LineDialog } from './line-dialog';
import { netTotal } from './net-total';
import { PaymentDialog } from './payment-dialog';
import { ProductSelector } from './product-selector';
import { RefundDialog } from './refund-dialog';
import { SaleAccount } from './sale-account';
import { SaleCorrections } from './sale-corrections';
import { SaleDetailsDialog } from './sale-details-dialog';
import { SaleStore } from './sale-store';

type Tab = 'products' | 'account';

/**
 * Venta: productos y cuenta en dos columnas o, en tablet vertical, en dos pestañas, con el total siempre
 * visible. Una venta completada o cancelada se muestra sin edición (RU-05-13).
 */
@Component({
    selector: 'app-sale',
    imports: [RouterLink, ButtonModule, TagModule, DateTimePipe, MoneyPipe, StateView, AdjustmentDialog, CancelDialog, DiscountDialog, LineDialog, PaymentDialog, ProductSelector, RefundDialog, SaleAccount, SaleCorrections, SaleDetailsDialog, TicketDialog],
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
                                <p-button [attr.tabindex]="-1" label="Salón" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" routerLink="/floor" />
                                @if (editable) {
                                    <p-button label="Datos de la venta" icon="pi pi-pencil" [outlined]="true" styleClass="min-h-[44px]" [disabled]="store.busy()" (onClick)="editingDetails.set(sale)" />
                                }
                                @if (sale.status === 'COMPLETED') {
                                    <p-button label="Ticket" icon="pi pi-print" [outlined]="true" styleClass="min-h-[44px]" [disabled]="!ticketSource()" (onClick)="ticketing.set(true)" />
                                }
                                @if (editable && sale.payments.length === 0) {
                                    <p-button label="Cancelar venta" icon="pi pi-times" severity="danger" [outlined]="true" styleClass="min-h-[44px]" [disabled]="store.busy() || confirming()" (onClick)="cancelling.set(sale)" />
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
                                        <app-product-selector
                                            [products]="catalog.value().products"
                                            [categories]="catalog.value().categories"
                                            [combos]="catalog.value().combos"
                                            [combosBlocked]="sale.discounts.length > 0"
                                            (picked)="add($event)"
                                            (comboPicked)="addCombo($event)"
                                        />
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
                                (changeCombo)="changeCombo($event.combo, $event.quantity)"
                                (removeCombo)="removeCombo($event)"
                                (addDiscount)="discounting.set(true)"
                                (removeDiscount)="removeDiscount($event)"
                            />
                            <app-sale-corrections [sale]="sale" (request)="adjusting.set(sale)" (requestRefund)="refunding.set(sale)" />
                        </section>
                    </div>

                    <div class="card sticky bottom-0 z-10 mt-4 mb-0! py-3! flex flex-wrap items-center justify-between gap-x-6 gap-y-2 border-t-2 border-primary shadow-lg">
                        <dl class="m-0 flex flex-1 flex-wrap items-baseline justify-between gap-x-6 gap-y-1" aria-live="polite">
                            @let totals = netTotal(sale);
                            <div class="flex items-baseline gap-2">
                                <dt class="text-xl">{{ totals ? 'Total neto' : 'Total' }}</dt>
                                <dd class="m-0 text-2xl font-semibold whitespace-nowrap">{{ (totals ? totals.net : sale.totalAmount) | money }}</dd>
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
                        <div class="flex flex-wrap gap-2 ml-auto">
                            @if (sale.status !== 'CANCELLED' && sale.balanceAmount > 0) {
                                <p-button label="Cobrar" icon="pi pi-wallet" styleClass="min-h-[44px]" [disabled]="store.busy() || confirming()" (onClick)="paying.set(true)" />
                            }
                            @if (editable) {
                                <p-button
                                    label="Completar"
                                    icon="pi pi-check"
                                    styleClass="min-h-[44px]"
                                    [outlined]="sale.balanceAmount > 0"
                                    [loading]="store.isPending('complete')"
                                    [disabled]="store.busy() || confirming() || sale.items.length === 0"
                                    (onClick)="complete(sale)"
                                />
                            }
                        </div>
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
        @if (cancelling(); as sale) {
            <app-cancel-dialog [sale]="sale" [name]="title()" (closed)="cancelling.set(null)" />
        }
        @if (adjusting(); as sale) {
            <app-adjustment-dialog [sale]="sale" (closed)="adjusting.set(null)" />
        }
        @if (refunding(); as sale) {
            <app-refund-dialog [sale]="sale" (closed)="refunding.set(null)" />
        }
        @if (discounting()) {
            <app-discount-dialog (closed)="discounting.set(false)" />
        }
        @if (ticketing() && ticketSource(); as source) {
            <app-ticket-dialog [source]="source" (closed)="ticketing.set(false)" />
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
    private readonly combosApi = inject(CombosApi);
    private readonly paymentMethodsApi = inject(PaymentMethodsApi);
    private readonly notifier = inject(Notifier);
    private readonly cash = inject(CashState);
    private readonly confirm = inject(Confirm);
    private readonly router = inject(Router);
    private readonly settings = inject(AppSettings);

    protected readonly store = inject(SaleStore);

    protected readonly statuses = SALE_STATUSES;

    protected readonly netTotal = netTotal;

    protected readonly tab = signal<Tab>('products');

    protected readonly editingLine = signal<{ item: SaleItem; version: string } | null>(null);

    protected readonly editingDetails = signal<Sale | null>(null);

    protected readonly discounting = signal(false);

    protected readonly adjusting = signal<Sale | null>(null);

    protected readonly refunding = signal<Sale | null>(null);

    protected readonly paying = signal(false);

    protected readonly ticketing = signal(false);

    protected readonly cancelling = signal<Sale | null>(null);

    /** Hay una confirmación abierta desde esta pantalla (RU-G-04). */
    protected readonly confirming = signal(false);

    /** Para nombrar la mesa, el empleado y los medios de pago, y para cobrar. */
    protected readonly lookups = rxResource({ stream: () => forkJoin({ tables: this.tablesApi.all(), employees: this.employeesApi.all(), paymentMethods: this.paymentMethodsApi.all() }) });

    /** El catálogo completo, leído al entrar. */
    protected readonly catalog = rxResource({ stream: () => forkJoin({ products: this.menuItemsApi.offered(), categories: this.categoriesApi.all(), combos: this.combosApi.offered() }) });

    protected readonly title = computed(() => {
        const sale = this.store.sale();

        if (sale?.saleType === 'DIRECT') {
            return 'Venta directa';
        }

        const table = this.lookups.hasValue() ? this.lookups.value().tables.find((candidate) => candidate.id === sale?.tableId) : undefined;

        return table ? `Mesa ${table.tableNumber}` : 'Venta de mesa';
    });

    /** Lo que lleva el ticket; sin las mesas, los empleados y los medios de pago, todavía no se puede armar. */
    protected readonly ticketSource = computed<TicketSource | null>(() => {
        const sale = this.store.sale();

        if (!sale || !this.lookups.hasValue()) {
            return null;
        }

        const { tables, employees, paymentMethods } = this.lookups.value();

        return {
            restaurant: { name: this.settings.name(), address: this.settings.address(), phone: this.settings.phone() },
            currencyCode: this.settings.currency(),
            timeZone: this.settings.timeZone(),
            sale,
            adjustments: this.store.adjustments(),
            refunds: this.store.refunds(),
            paymentMethods,
            tableNumber: tables.find((table) => table.id === sale.tableId)?.tableNumber ?? null,
            employeeName: sale.employeeId === null ? null : employeeName(employees, sale.employeeId)
        };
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
                this.cancelling.set(null);
                this.adjusting.set(null);
                this.refunding.set(null);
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

    protected addCombo(combo: Combo): void {
        this.store.addCombo(combo.id).subscribe({
            error: (error: ApiError) => {
                this.report(`No se agregó ${combo.name}`, error);

                if (error.code === 'sales.combo_not_offered' || error.code === 'sales.combo_discount_exceeds') {
                    this.catalog.reload();
                }
            }
        });
    }

    protected changeCombo(combo: SaleCombo, quantity: number): void {
        this.store.updateCombo(combo.saleComboId, quantity).subscribe({ error: (error: ApiError) => this.report(`No se cambió ${combo.name}`, error) });
    }

    protected removeCombo(combo: SaleCombo): void {
        this.store.removeCombo(combo.saleComboId).subscribe({ error: (error: ApiError) => this.report(`No se quitó ${combo.name}`, error) });
    }

    protected remove(item: SaleItem): void {
        this.store.removeItem(item.id).subscribe({ error: (error: ApiError) => this.report(`No se quitó ${item.itemName}`, error) });
    }

    protected removeDiscount(discount: SaleDiscount): void {
        this.store.removeDiscount(discount.discountId).subscribe({ error: (error: ApiError) => this.report(`No se quitó ${discount.name}`, error) });
    }

    /** Se puede completar con saldo pendiente, que la confirmación muestra (RU-05-11). */
    protected async complete(sale: Sale): Promise<void> {
        if (this.confirming() || this.store.busy()) {
            return;
        }

        if (this.cash.session() === null) {
            await this.offerCash();
            return;
        }

        const money = (value: number) => formatMoney(value, this.settings.currency());
        const balance = sale.balanceAmount > 0 ? `Queda un saldo pendiente de ${money(sale.balanceAmount)}, que se podrá cobrar después.` : 'No queda saldo pendiente.';

        const totals = netTotal(sale);
        const amount = totals ? `${money(totals.net)} (total ${money(sale.totalAmount)} menos ${money(totals.adjusted)} en anulaciones y cortesías)` : money(sale.totalAmount);

        this.confirming.set(true);
        const accepted = await this.confirm.ask({
            header: 'Completar venta',
            message: `Se completará ${this.title()} (venta #${sale.id}) por ${amount}. ${balance} Una venta completada no se edita ni se cancela. ¿Completarla?`,
            acceptLabel: 'Completar'
        });
        this.confirming.set(false);

        // Mientras se confirmaba, la pantalla pudo pasar a otra venta.
        if (!accepted || this.store.sale()?.id !== sale.id) {
            return;
        }

        this.store.complete().subscribe({
            next: (completed) => {
                const totals = netTotal(completed);
                const total = totals ? `Total neto: ${money(totals.net)}` : `Total: ${money(completed.totalAmount)}`;

                this.notifier.success('Venta completada', `${total}. Saldo: ${money(completed.balanceAmount)}.`);
            },
            error: (error: ApiError) => {
                if (error.code === 'cash.session_required') {
                    void this.offerCash();
                } else {
                    this.report('No se completó la venta', error);
                }
            }
        });
    }

    /** Sin caja abierta no se completa: se avisa y se ofrece abrirla (RU-05-10). */
    private async offerCash(): Promise<void> {
        this.cash.reload();
        this.confirming.set(true);
        const accepted = await this.confirm.ask({
            header: 'La caja está cerrada',
            message: 'Para completar la venta, primero hay que abrir la caja. ¿Ir a abrirla?',
            acceptLabel: 'Abrir caja'
        });
        this.confirming.set(false);

        if (accepted) {
            void this.router.navigate(['/cash']);
        }
    }

    /** La falta de respuesta y el cambio de versión ya los avisó el interceptor. */
    private report(summary: string, error: ApiError): void {
        if (!error.isUnavailable && !error.isModifiedConflict) {
            this.notifier.warn(summary, error.message);
        }
    }
}
