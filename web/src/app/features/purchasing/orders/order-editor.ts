import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectModule } from '@openng/optimus-ui/select';
import { TagModule } from '@openng/optimus-ui/tag';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { map, tap } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Ingredient, IngredientsApi } from '@/app/features/inventory/ingredients/ingredients-api';
import { Confirm, ConfirmRequest } from '@/app/shared/confirm/confirm';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { formatMoney, localDateIn } from '@/app/shared/format/format';
import { DateTimePipe, LocalDatePipe, MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { purchaseLineTotal, purchaseOrderTotal } from '@/app/shared/money/money';
import { StateView } from '@/app/shared/state-view/state-view';
import { Supplier, SuppliersApi } from '../suppliers/suppliers-api';
import { PURCHASE_ORDER_STATUSES, orderName } from './order-status';
import { PurchaseOrder, PurchaseOrderData, PurchaseOrderItem, PurchaseOrderTransition, PurchaseOrdersApi } from './purchase-orders-api';

type Row = FormGroup<{ ingredientId: FormControl<number | null>; quantity: FormControl<number | null>; unitPrice: FormControl<number | null> }>;

interface Option {
    value: number;
    label: string;
}

const MAX_AMOUNT = 9999999999.9999;

const DONE: Record<PurchaseOrderTransition, string> = { order: 'Orden pedida', receive: 'Orden recibida', cancel: 'Orden cancelada' };

function newRow(item?: PurchaseOrderItem): Row {
    return new FormGroup({
        ingredientId: new FormControl<number | null>(item?.ingredientId ?? null, Validators.required),
        quantity: new FormControl<number | null>(item?.quantity ?? null, [Validators.required, Validators.min(0.0001), Validators.max(MAX_AMOUNT)]),
        unitPrice: new FormControl<number | null>(item?.unitPrice ?? null, [Validators.required, Validators.min(0), Validators.max(MAX_AMOUNT)])
    });
}

/** Las opciones activas y, para poder mostrarla, la elegida aunque esté inactiva. */
function selectable(all: { id: number; name: string; isActive: boolean }[], selected: number | null): Option[] {
    return all.filter((entry) => entry.isActive || entry.id === selected).map((entry) => ({ value: entry.id, label: entry.isActive ? entry.name : `${entry.name} (inactivo)` }));
}

/**
 * Una orden de compra: alta, edición de un borrador y consulta, con las acciones que admite su estado
 * (RU-07-05).
 */
@Component({
    selector: 'app-purchase-order-editor',
    imports: [ReactiveFormsModule, RouterLink, ButtonModule, InputNumberModule, InputTextModule, MessageModule, SelectModule, TagModule, TextareaModule, DateTimePipe, LocalDatePipe, MoneyPipe, QuantityPipe, FieldError, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="max-w-5xl">
        <app-state-view [loading]="loading()" [error]="error()" (retry)="reload()">
            @if (!loading()) {
                <section class="card" aria-labelledby="orderTitle">
                    <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                        <div class="flex flex-wrap items-center gap-3">
                            <h1 id="orderTitle" class="text-2xl! m-0! break-all">{{ current() ? name(current()!) : 'Nueva orden de compra' }}</h1>
                            @if (current(); as order) {
                                <p-tag [value]="statuses[order.status].label" [severity]="statuses[order.status].severity" />
                            }
                        </div>
                        <p-button [attr.tabindex]="-1" label="Órdenes" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" routerLink="/purchasing/orders" />
                    </div>

                    @if (editable()) {
                        <form [formGroup]="form" (ngSubmit)="save()" class="flex flex-col gap-4" novalidate>
                            @if (failure(); as message) {
                                <p-message severity="error" role="alert">{{ message }}</p-message>
                            }

                            <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                                <div>
                                    <label for="orderSupplier" class="block font-medium mb-2">Proveedor</label>
                                    <p-select
                                        inputId="orderSupplier"
                                        formControlName="supplierId"
                                        [options]="supplierOptions()"
                                        placeholder="Elegir proveedor"
                                        emptyMessage="No hay proveedores activos."
                                        [filter]="true"
                                        filterBy="label"
                                        styleClass="w-full min-h-[44px] items-center"
                                    />
                                    <app-field-error [control]="form.controls.supplierId" />
                                    @if (isSupplierInactive()) {
                                        <small class="block mt-1 text-red-700 dark:text-red-400">El proveedor está inactivo: no se podrá pedir la orden.</small>
                                    }
                                </div>
                                <div>
                                    <label for="orderNumber" class="block font-medium mb-2">Número (opcional)</label>
                                    <input pInputText id="orderNumber" autocomplete="off" formControlName="orderNumber" class="w-full min-h-[44px]" />
                                    <app-field-error [control]="form.controls.orderNumber" />
                                </div>
                                <div>
                                    <label for="orderDate" class="block font-medium mb-2">Fecha</label>
                                    <input pInputText id="orderDate" type="date" formControlName="orderDate" class="w-full min-h-[44px]" />
                                    <app-field-error [control]="form.controls.orderDate" />
                                </div>
                            </div>

                            <div>
                                <label for="orderNotes" class="block font-medium mb-2">Observaciones (opcional)</label>
                                <textarea pTextarea id="orderNotes" formControlName="notes" rows="2" class="w-full"></textarea>
                                <app-field-error [control]="form.controls.notes" />
                            </div>

                            <h2 class="text-xl! m-0!">Líneas</h2>

                            @for (row of rows.controls; track row; let index = $index) {
                                <div [formGroup]="row" class="grid grid-cols-2 lg:grid-cols-[2fr_1fr_1fr_1fr_auto] gap-3 items-start border-b border-surface pb-4">
                                    <div class="col-span-2 lg:col-span-1">
                                        <label [for]="'orderIngredient' + index" class="block font-medium mb-2">Ingrediente</label>
                                        <p-select
                                            [inputId]="'orderIngredient' + index"
                                            formControlName="ingredientId"
                                            [options]="ingredientOptions(row.controls.ingredientId.value)"
                                            placeholder="Elegir ingrediente"
                                            [filter]="true"
                                            filterBy="label"
                                            appendTo="body"
                                            styleClass="w-full min-h-[44px] items-center"
                                        />
                                        <app-field-error [control]="row.controls.ingredientId" />
                                        @if (isInactive(row.controls.ingredientId.value)) {
                                            <small class="block mt-1 text-red-700 dark:text-red-400" role="alert">El ingrediente está inactivo: quítelo para guardar.</small>
                                        }
                                    </div>
                                    <div>
                                        <label [for]="'orderQuantity' + index" class="block font-medium mb-2">Cantidad{{ unitSuffix(row.controls.ingredientId.value) }}</label>
                                        <p-inputnumber [inputId]="'orderQuantity' + index" formControlName="quantity" mode="decimal" locale="es-AR" [maxFractionDigits]="4" styleClass="w-full" inputStyleClass="w-full min-h-[44px]" />
                                        <app-field-error [control]="row.controls.quantity" />
                                    </div>
                                    <div>
                                        <label [for]="'orderPrice' + index" class="block font-medium mb-2">Precio unitario</label>
                                        <p-inputnumber [inputId]="'orderPrice' + index" formControlName="unitPrice" mode="decimal" locale="es-AR" [maxFractionDigits]="4" styleClass="w-full" inputStyleClass="w-full min-h-[44px]" />
                                        <app-field-error [control]="row.controls.unitPrice" />
                                    </div>
                                    <div class="lg:text-right">
                                        <span class="block font-medium mb-2">Total</span>
                                        <span class="flex items-center lg:justify-end min-h-[44px] whitespace-nowrap">{{ (lineTotal(row) | money) || '—' }}</span>
                                    </div>
                                    <p-button
                                        icon="pi pi-trash"
                                        severity="danger"
                                        [text]="true"
                                        [rounded]="true"
                                        ariaLabel="Quitar línea"
                                        title="Quitar"
                                        class="justify-self-end self-end lg:self-start lg:mt-8"
                                        styleClass="min-h-[44px] min-w-[44px]"
                                        [disabled]="busy()"
                                        (onClick)="remove(index)"
                                    />
                                </div>
                            } @empty {
                                <p class="text-center text-muted-color py-4 m-0">Sin líneas.</p>
                            }

                            <div class="flex flex-wrap items-center justify-between gap-4">
                                <p-button label="Agregar línea" icon="pi pi-plus" [outlined]="true" styleClass="min-h-[44px]" [disabled]="busy()" (onClick)="add()" />
                                <p class="text-xl font-semibold m-0">{{ unsaved() ? 'Total (vista previa)' : 'Total' }}: {{ total() | money }}</p>
                            </div>

                            @if (current() && form.dirty) {
                                <p class="text-muted-color text-right m-0">Guarde los cambios antes de pedir la orden.</p>
                            }

                            <div class="flex flex-wrap justify-end gap-2">
                                @if (current()) {
                                    <p-button label="Cancelar orden" severity="danger" [outlined]="true" styleClass="min-h-[44px]" [disabled]="busy()" (onClick)="cancel()" />
                                    <p-button type="submit" label="Guardar" severity="secondary" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="busy()" />
                                    <p-button label="Pedir" icon="pi pi-send" styleClass="min-h-[44px]" [disabled]="busy() || form.dirty" (onClick)="order()" />
                                } @else {
                                    <p-button type="submit" label="Crear borrador" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="busy()" />
                                }
                            </div>
                        </form>
                    } @else if (current(); as order) {
                        <dl class="grid grid-cols-1 md:grid-cols-3 gap-4 mt-0">
                            <div>
                                <dt class="text-muted-color">Proveedor</dt>
                                <dd class="m-0 break-words">{{ supplierName(order.supplierId) }}</dd>
                            </div>
                            <div>
                                <dt class="text-muted-color">Fecha</dt>
                                <dd class="m-0">{{ order.orderDate | localDate }}</dd>
                            </div>
                            @if (order.receivedAt) {
                                <div>
                                    <dt class="text-muted-color">Recibida</dt>
                                    <dd class="m-0">{{ order.receivedAt | dateTime }}</dd>
                                </div>
                            }
                            @if (order.notes) {
                                <div class="md:col-span-3">
                                    <dt class="text-muted-color">Observaciones</dt>
                                    <dd class="m-0 whitespace-pre-line break-words">{{ order.notes }}</dd>
                                </div>
                            }
                        </dl>

                        <div class="overflow-x-auto">
                            <table class="w-full border-collapse">
                                <thead>
                                    <tr class="border-b border-surface">
                                        <th class="text-left py-2 pr-3">Ingrediente</th>
                                        <th class="text-right py-2 px-3">Cantidad</th>
                                        <th class="text-right py-2 px-3">Precio unitario</th>
                                        <th class="text-right py-2 pl-3">Total</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    @for (item of order.items; track item.id) {
                                        <tr class="border-b border-surface">
                                            <td class="py-2 pr-3 break-words">{{ ingredientName(item.ingredientId) }}</td>
                                            <td class="text-right py-2 px-3 whitespace-nowrap">{{ item.quantity | quantity: 4 }} {{ byId().get(item.ingredientId)?.baseUnit }}</td>
                                            <td class="text-right py-2 px-3 whitespace-nowrap">{{ item.unitPrice | quantity: 4 }}</td>
                                            <td class="text-right py-2 pl-3 whitespace-nowrap">{{ item.lineTotalAmount | money }}</td>
                                        </tr>
                                    }
                                </tbody>
                            </table>
                        </div>

                        <p class="text-xl font-semibold text-right">Total: {{ order.totalAmount | money }}</p>

                        @if (order.status === 'ORDERED') {
                            <div class="flex flex-wrap justify-end gap-2">
                                <p-button label="Cancelar orden" severity="danger" [outlined]="true" styleClass="min-h-[44px]" [disabled]="busy()" (onClick)="cancel()" />
                                <p-button label="Recibir" icon="pi pi-download" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="busy()" (onClick)="receive()" />
                            </div>
                        }
                    }
                </section>
            }
        </app-state-view>
    </div>`
})
export class PurchaseOrderEditor {
    private readonly orders = inject(PurchaseOrdersApi);
    private readonly suppliersApi = inject(SuppliersApi);
    private readonly ingredientsApi = inject(IngredientsApi);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);
    private readonly settings = inject(AppSettings);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    /** `null` para un alta: la ruta `orders/new` no tiene identificador. */
    private readonly id = toSignal(this.route.paramMap.pipe(map((params) => (params.has('id') ? Number(params.get('id')) : null))), { requireSync: true });

    protected readonly rows = new FormArray<Row>([]);

    protected readonly form = new FormGroup({
        supplierId: new FormControl<number | null>(null, Validators.required),
        orderNumber: new FormControl('', { nonNullable: true, validators: Validators.maxLength(50) }),
        orderDate: new FormControl(localDateIn(this.settings.timeZone(), new Date()), { nonNullable: true, validators: Validators.required }),
        notes: new FormControl('', { nonNullable: true, validators: Validators.maxLength(1000) }),
        items: this.rows
    });

    private readonly resource = rxResource({ params: () => this.id() ?? undefined, stream: ({ params }) => this.orders.get(params).pipe(tap((order) => this.fill(order))) });

    private readonly suppliers = rxResource({ stream: () => this.suppliersApi.all() });

    private readonly ingredients = rxResource({ stream: () => this.ingredientsApi.all() });

    /** La orden en pantalla; `undefined` en un alta. */
    protected readonly current = computed(() => (this.resource.hasValue() ? this.resource.value() : undefined));

    protected readonly editable = computed(() => this.id() === null || this.current()?.status === 'DRAFT');

    protected readonly error = computed(() => this.resource.error() ?? this.suppliers.error() ?? this.ingredients.error());

    protected readonly loading = computed(() => (this.id() !== null && !this.resource.hasValue()) || !this.suppliers.hasValue() || !this.ingredients.hasValue());

    private readonly allSuppliers = computed<Supplier[]>(() => (this.suppliers.hasValue() ? this.suppliers.value() : []));

    protected readonly byId = computed(() => new Map<number, Ingredient>((this.ingredients.hasValue() ? this.ingredients.value() : []).map((ingredient) => [ingredient.id, ingredient])));

    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    protected readonly statuses = PURCHASE_ORDER_STATUSES;
    protected readonly name = orderName;

    /** Una escritura en curso o una relectura: la versión en pantalla está por cambiar. */
    protected busy(): boolean {
        return this.submitting() || this.resource.isLoading();
    }

    protected supplierOptions(): Option[] {
        return selectable(this.allSuppliers(), this.form.controls.supplierId.value);
    }

    protected isSupplierInactive(): boolean {
        return this.allSuppliers().find((supplier) => supplier.id === this.form.controls.supplierId.value)?.isActive === false;
    }

    protected supplierName(id: number): string {
        return this.allSuppliers().find((supplier) => supplier.id === id)?.name ?? '—';
    }

    protected ingredientOptions(selected: number | null): Option[] {
        return selectable([...this.byId().values()], selected);
    }

    protected ingredientName(id: number): string {
        return this.byId().get(id)?.name ?? '—';
    }

    protected isInactive(id: number | null): boolean {
        return id !== null && this.byId().get(id)?.isActive === false;
    }

    protected unitSuffix(id: number | null): string {
        const unit = id === null ? undefined : this.byId().get(id)?.baseUnit;

        return unit ? ` (${unit})` : '';
    }

    /** Hay algo que la API todavía no calculó. */
    protected unsaved(): boolean {
        return !this.current() || this.form.dirty;
    }

    /** El de la API mientras no haya cambios; después, la vista previa (RU-07-06). */
    protected lineTotal(row: Row): number | null {
        const saved = this.unsaved() ? undefined : this.current()?.items[this.rows.controls.indexOf(row)];
        const { quantity, unitPrice } = row.getRawValue();

        return saved ? saved.lineTotalAmount : purchaseLineTotal(quantity, unitPrice);
    }

    protected total(): number {
        return this.unsaved() ? purchaseOrderTotal(this.rows.getRawValue()) : this.current()!.totalAmount;
    }

    protected add(): void {
        this.rows.push(newRow());
        this.form.markAsDirty();
    }

    protected remove(index: number): void {
        this.rows.removeAt(index);
        this.form.markAsDirty();
        this.failure.set(null);
    }

    protected reload(): void {
        this.resource.reload();
        this.suppliers.reload();
        this.ingredients.reload();
    }

    protected save(): void {
        if (this.busy() || !this.editable()) {
            return;
        }

        if (this.form.invalid || this.rows.controls.some((row) => this.isInactive(row.controls.ingredientId.value))) {
            this.form.markAllAsTouched();
            return;
        }

        this.submitting.set(true);
        this.failure.set(null);

        const { supplierId, orderNumber, orderDate, notes, items } = this.form.getRawValue();
        // Los validadores garantizan que el proveedor y cada línea están completos.
        const data: PurchaseOrderData = {
            supplierId: supplierId!,
            orderNumber: orderNumber.trim() || null,
            orderDate,
            notes: notes.trim() || null,
            items: items.map((item) => ({ ingredientId: item.ingredientId!, quantity: item.quantity!, unitPrice: item.unitPrice! }))
        };
        const order = this.current();
        const request = order ? this.orders.update(order.id, { ...data, version: order.version }) : this.orders.create(data);

        request.subscribe({
            next: (saved) => {
                this.submitting.set(false);
                this.notifier.success(order ? 'Orden guardada' : 'Borrador creado', orderName(saved));

                if (order) {
                    this.show(saved);
                } else {
                    this.router.navigate(['/purchasing/orders', saved.id], { replaceUrl: true });
                }
            },
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    protected order(): void {
        this.apply('order', ['DRAFT'], (order) => ({
            header: 'Pedir orden',
            message: `Se pedirá ${orderName(order)} a ${this.supplierName(order.supplierId)} por ${this.money(order.totalAmount)}. Ya no podrá editarse. ¿Pedir la orden?`,
            acceptLabel: 'Pedir'
        }));
    }

    protected receive(): void {
        this.apply('receive', ['ORDERED'], (order) => ({
            header: 'Recibir orden',
            message: `La recepción de ${orderName(order)} (${this.money(order.totalAmount)}) es total: ingresa al stock todas sus líneas y actualiza el costo de los ingredientes. No se puede deshacer. ¿Recibir la orden?`,
            acceptLabel: 'Recibir'
        }));
    }

    protected cancel(): void {
        this.apply('cancel', ['DRAFT', 'ORDERED'], (order) => ({
            header: 'Cancelar orden',
            message: `Se cancelará ${orderName(order)} de ${this.supplierName(order.supplierId)} por ${this.money(order.totalAmount)}. No se puede deshacer. ¿Cancelar la orden?`,
            acceptLabel: 'Cancelar orden',
            danger: true
        }));
    }

    /** Confirma y pide un cambio de estado (RU-G-11). */
    private async apply(action: PurchaseOrderTransition, from: PurchaseOrder['status'][], request: (order: PurchaseOrder) => ConfirmRequest): Promise<void> {
        const order = this.current();

        if (!order || !from.includes(order.status) || this.busy() || !(await this.confirm.ask(request(order))) || this.busy()) {
            return;
        }

        this.submitting.set(true);
        this.failure.set(null);

        this.orders.transition(order.id, action).subscribe({
            next: (changed) => {
                this.submitting.set(false);
                this.show(changed);
                this.notifier.success(DONE[action], orderName(changed));
            },
            error: (error: ApiError) => {
                this.submitting.set(false);

                // Los demás avisos los muestra el interceptor.
                if (!error.isModifiedConflict && !error.isUnavailable && error.status !== 403 && error.status !== 429) {
                    this.notifier.warn('No se pudo cambiar el estado', error.message);
                }

                // El estado, el proveedor o un ingrediente pudieron cambiar (RU-G-05).
                this.reload();
            }
        });
    }

    /** Reemplaza la orden en pantalla con la respuesta de la API. */
    private show(order: PurchaseOrder): void {
        this.fill(order);
        this.resource.set(order);
    }

    private fill(order: PurchaseOrder): void {
        this.rows.clear();
        order.items.forEach((item) => this.rows.push(newRow(item)));
        this.form.patchValue({ supplierId: order.supplierId, orderNumber: order.orderNumber ?? '', orderDate: order.orderDate, notes: order.notes ?? '' });
        this.form.markAsPristine();
        this.form.markAsUntouched();
        this.failure.set(null);
    }

    private money(amount: number): string {
        return formatMoney(amount, this.settings.currency());
    }

    private showFailure(error: ApiError): void {
        if (error.isUnavailable || error.isModifiedConflict) {
            // El aviso ya lo mostró el interceptor. Se vuelve a leer antes de permitir repetir (RU-G-05, RU-G-06).
            if (this.id() === null) {
                this.router.navigate(['/purchasing/orders']);
            } else {
                this.resource.reload();
            }
        } else if (error.code === 'purchase_orders.number_taken') {
            this.form.controls.orderNumber.setErrors({ server: error.message });
            this.form.controls.orderNumber.markAsTouched();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else if (error.code === 'purchase_orders.not_draft') {
            this.notifier.warn('No se pudo guardar', error.message);
            this.resource.reload();
        } else {
            this.failure.set(error.message);

            // Un ingrediente o el proveedor cambió o ya no existe: conserva lo escrito y actualiza las opciones.
            if (error.code === 'ingredients.inactive' || error.status === 404) {
                this.suppliers.reload();
                this.ingredients.reload();
            }
        }
    }
}
