import { Injectable, OnDestroy, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AsyncSubject, EMPTY, Observable, Subject, catchError, concatMap, defer, finalize, forkJoin, map, of, switchMap, tap } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { CombosApi } from '@/app/features/catalog/combos/combos-api';
import { MenuItemsApi } from '@/app/features/catalog/menu-items/menu-items-api';
import { Adjustment, AdjustmentData, AdjustmentsApi } from '@/app/features/reversals/adjustments-api';
import { Refund, RefundData, RefundsApi } from '@/app/features/reversals/refunds-api';
import { PaymentData, Sale, SaleDetailsData, SaleItemData, SalesApi } from '../sales-api';
import { comboToIncrease } from './combo-to-increase';
import { lineToIncrease } from './line-to-increase';

/** Rechazos que indican que la venta en pantalla ya no es la vigente. */
export const OUTDATED_CODES = [
    'sales.modified',
    'sales.not_open',
    'sales.not_payable',
    'sales.already_completed',
    'sales.has_payments',
    'sales.not_found',
    'sales.item_not_found',
    'sales.discount_already_applied',
    'sales.discount_not_applied',
    'sales.item_has_adjustments',
    'sales.combo_not_found',
    'sales.item_in_combo',
    'sales.combo_with_discounts',
    'adjustments.not_found',
    'adjustments.not_pending',
    'adjustments.sale_cancelled',
    'refunds.not_found',
    'refunds.not_pending',
    'refunds.sale_not_completed'
];

/** El saldo o las correcciones en pantalla pueden no ser los vigentes: se releen, y se puede corregir el pedido. */
const CORRECTABLE_CODES = ['sales.payment_exceeds_balance', 'adjustments.exceeds_balance', 'adjustments.exceeds_line_quantity', 'refunds.exceeds_line_quantity', 'refunds.exceeds_unit_amount', 'refunds.exceeds_collected'];

interface Operation {
    key: string;
    /** La lectura de la venta sobre la que se pidió. */
    generation: number;
    request: (sale: Sale) => Observable<Sale>;
    /** La respuesta no trae la venta: hay que releerla. */
    reread: boolean;
    result: AsyncSubject<Sale>;
}

/**
 * La venta en pantalla y la cola de sus operaciones, que se envían de a una; cada respuesta reemplaza la venta
 * (RU-05-06). Los ajustes y reintegros se releen junto con ella. Cada operación devuelve un observable con su resultado, que termina sin valor si no se envió.
 * Vive lo que la pantalla.
 */
@Injectable()
export class SaleStore implements OnDestroy {
    private readonly api = inject(SalesApi);
    private readonly adjustmentsApi = inject(AdjustmentsApi);
    private readonly refundsApi = inject(RefundsApi);
    private readonly menuItemsApi = inject(MenuItemsApi);
    private readonly combosApi = inject(CombosApi);
    private readonly notifier = inject(Notifier);
    private readonly queue = new Subject<Operation>();
    private readonly loads = new Subject<void>();
    private readonly current = signal<Sale | undefined>(undefined);
    private readonly failure = signal<ApiError | null>(null);
    private readonly currentAdjustments = signal<Adjustment[]>([]);
    private readonly currentRefunds = signal<Refund[]>([]);
    private readonly keys = signal<ReadonlySet<string>>(new Set());
    private id = 0;
    private generation = 0;

    /** `undefined` mientras se lee. */
    readonly sale = this.current.asReadonly();

    /** Los ajustes de la venta en pantalla. */
    readonly adjustments = this.currentAdjustments.asReadonly();

    /** Los reintegros de la venta en pantalla. */
    readonly refunds = this.currentRefunds.asReadonly();

    /** Fallo de la última lectura; en ese caso `sale` es `undefined`. */
    readonly error = this.failure.asReadonly();

    /** Hay operaciones en curso o en espera: la versión en pantalla está por cambiar. */
    readonly busy = computed(() => this.keys().size > 0);

    constructor() {
        this.loads
            .pipe(
                switchMap(() => this.read()),
                takeUntilDestroyed()
            )
            .subscribe();

        // Sin cortar al salir de la pantalla: lo que quedó en cola se envía igual.
        this.queue.pipe(concatMap((operation) => this.execute(operation))).subscribe();
    }

    ngOnDestroy(): void {
        this.queue.complete();
    }

    load(id: number): void {
        this.id = id;
        this.generation++;
        this.current.set(undefined);
        this.currentAdjustments.set([]);
        this.currentRefunds.set([]);
        this.failure.set(null);
        this.loads.next();
    }

    retry(): void {
        this.load(this.id);
    }

    /** La misma operación no se repite mientras está en curso (RU-G-04). */
    isPending(key: string): boolean {
        return this.keys().has(key);
    }

    /** Suma una unidad del producto: a una línea que ya lo tenga o, si ninguna sirve, en una nueva (RU-05-05). */
    addItem(menuItemId: number): Observable<Sale> {
        return this.run(`add:${menuItemId}`, (sale) => this.addUnit(sale, menuItemId));
    }

    updateItem(itemId: number, data: SaleItemData & { version: string }): Observable<Sale> {
        return this.run(`item:${itemId}`, (sale) => this.api.updateItem(sale.id, itemId, data));
    }

    removeItem(itemId: number): Observable<Sale> {
        return this.run(`item:${itemId}`, (sale) => this.api.removeItem(sale.id, itemId));
    }

    /** Suma uno al combo igual que ya esté en la venta o, si no lo hay, lo agrega (RU-12-03). */
    addCombo(comboId: number): Observable<Sale> {
        return this.run(`combo:${comboId}`, (sale) => this.addOneCombo(sale, comboId));
    }

    updateCombo(saleComboId: number, quantity: number): Observable<Sale> {
        return this.run(`saleCombo:${saleComboId}`, (sale) => this.api.updateCombo(sale.id, saleComboId, quantity));
    }

    removeCombo(saleComboId: number): Observable<Sale> {
        return this.run(`saleCombo:${saleComboId}`, (sale) => this.api.removeCombo(sale.id, saleComboId));
    }

    updateDetails(data: SaleDetailsData): Observable<Sale> {
        return this.run('details', (sale) => this.api.update(sale.id, data));
    }

    applyDiscount(discountId: number): Observable<Sale> {
        return this.run(`discount:${discountId}`, (sale) => this.api.applyDiscount(sale.id, discountId));
    }

    removeDiscount(discountId: number): Observable<Sale> {
        return this.run(`discount:${discountId}`, (sale) => this.api.removeDiscount(sale.id, discountId));
    }

    pay(payment: PaymentData): Observable<Sale> {
        return this.run('payment', (sale) => this.api.pay(sale.id, payment));
    }

    complete(): Observable<Sale> {
        return this.run('complete', (sale) => this.api.complete(sale.id));
    }

    cancel(reason: string): Observable<Sale> {
        return this.run('cancel', (sale) => this.api.cancel(sale.id, reason));
    }

    /** Entrega el ajuste creado, con el importe que calculó la API (RU-06-04). */
    requestAdjustment(data: AdjustmentData): Observable<Adjustment> {
        let created: Adjustment;

        return this.run('adjustment', (sale) => this.adjustmentsApi.request(sale.id, data).pipe(map((adjustment) => ((created = adjustment), sale))), true).pipe(map(() => created));
    }

    cancelAdjustment(id: number): Observable<Sale> {
        return this.run(`adjustment:${id}`, (sale) => this.adjustmentsApi.cancel(id).pipe(map(() => sale)), true);
    }

    /** Entrega el reintegro creado, con su total. */
    requestRefund(data: RefundData): Observable<Refund> {
        let created: Refund;

        return this.run('refund', (sale) => this.refundsApi.request(sale.id, data).pipe(map((refund) => ((created = refund), sale))), true).pipe(map(() => created));
    }

    cancelRefund(id: number): Observable<Sale> {
        return this.run(`refund:${id}`, (sale) => this.refundsApi.cancel(id).pipe(map(() => sale)), true);
    }

    private addUnit(sale: Sale, menuItemId: number): Observable<Sale> {
        const addLine = () => this.api.addItem(sale.id, { menuItemId, quantity: 1, notes: null });

        if (!sale.items.some((item) => item.menuItemId === menuItemId)) {
            return addLine();
        }

        // El precio y la oferta se leen ahora: la API no los comprueba al editar una línea.
        return this.menuItemsApi.get(menuItemId).pipe(
            switchMap((product) => {
                const line = product.isOffered ? lineToIncrease(sale.items, this.adjustments(), product) : undefined;

                // El alta de un producto que dejó de ofrecerse la rechaza la API.
                return line ? this.api.updateItem(sale.id, line.id, { quantity: Math.round(line.quantity * 1000 + 1000) / 1000, notes: null, version: sale.version }) : addLine();
            })
        );
    }

    private addOneCombo(sale: Sale, comboId: number): Observable<Sale> {
        const add = () => this.api.addCombo(sale.id, comboId, 1);

        if (!sale.combos.some((added) => added.comboId === comboId)) {
            return add();
        }

        // El combo se lee ahora: la API no comprueba la oferta ni los precios al cambiar la cantidad.
        return this.combosApi.get(comboId).pipe(
            switchMap((combo) => {
                const added = combo.isOffered ? comboToIncrease(sale, this.adjustments(), combo) : undefined;

                return added ? this.api.updateCombo(sale.id, added.saleComboId, added.quantity + 1) : add();
            })
        );
    }

    private run(key: string, request: Operation['request'], reread = false): Observable<Sale> {
        if (!this.current() || this.isPending(key)) {
            return EMPTY;
        }

        const result = new AsyncSubject<Sale>();

        this.keys.update((keys) => new Set(keys).add(key));
        this.queue.next({ key, request, reread, result, generation: this.generation });

        return result.asObservable();
    }

    private execute(operation: Operation): Observable<unknown> {
        return defer(() => {
            const sale = this.current();

            if (operation.generation !== this.generation || !sale) {
                return EMPTY;
            }

            return operation.request(sale).pipe(
                tap((updated) => {
                    if (operation.generation === this.generation && !operation.reread) {
                        this.current.set(updated);
                    }
                }),
                // Con ajustes, un cambio en la venta puede cambiarles el importe o el estado.
                concatMap((updated) => (operation.generation === this.generation && (operation.reread || this.adjustments().length > 0) ? this.read().pipe(map(() => updated)) : of(updated))),
                tap((updated) => operation.result.next(updated)),
                catchError((error: ApiError) => this.recover(operation, error))
            );
        }).pipe(
            finalize(() => {
                this.keys.update((keys) => new Set([...keys].filter((key) => key !== operation.key)));
                operation.result.complete();
            })
        );
    }

    /** El fallo se entrega a quien pidió la operación, después de releer la venta si hace falta. */
    private recover(operation: Operation, error: ApiError): Observable<unknown> {
        const lost = error.isUnavailable;

        const outdated = OUTDATED_CODES.includes(error.code) || CORRECTABLE_CODES.includes(error.code);

        if (operation.generation !== this.generation || (!lost && !outdated)) {
            operation.result.error(error);
            return EMPTY;
        }

        if (lost) {
            // No se sabe si se aplicó: se descarta lo que esperaba y no se opera hasta releer (RU-05-09).
            if (this.keys().size > 1) {
                this.notifier.warn('No se enviaron las demás operaciones', 'Revise la venta antes de repetirlas.');
            }

            this.generation++;
            this.current.set(undefined);
        }

        return this.read().pipe(tap({ complete: () => operation.result.error(error) }));
    }

    private read(): Observable<unknown> {
        const generation = this.generation;

        return forkJoin({ sale: this.api.get(this.id), adjustments: this.adjustmentsApi.forSale(this.id), refunds: this.refundsApi.forSale(this.id) }).pipe(
            tap(({ sale, adjustments, refunds }) => {
                if (generation === this.generation) {
                    this.currentAdjustments.set(adjustments);
                    this.currentRefunds.set(refunds);
                    this.current.set(sale);
                    this.failure.set(null);
                }
            }),
            catchError((error: ApiError) => {
                if (generation === this.generation) {
                    this.current.set(undefined);
                    this.failure.set(error);
                }

                return of(null);
            })
        );
    }
}
