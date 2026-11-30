import { Injectable, OnDestroy, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AsyncSubject, EMPTY, Observable, Subject, catchError, concatMap, defer, finalize, of, switchMap, tap } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { PaymentData, Sale, SaleDetailsData, SaleItemData, SalesApi } from '../sales-api';

/** Rechazos que indican que la venta en pantalla ya no es la vigente. */
export const OUTDATED_CODES = ['sales.modified', 'sales.not_open', 'sales.not_payable', 'sales.already_completed', 'sales.has_payments', 'sales.not_found', 'sales.item_not_found', 'sales.discount_already_applied', 'sales.discount_not_applied'];

/** El saldo en pantalla puede no ser el vigente: se relee, y quien cobraba puede corregir el importe. */
const STALE_BALANCE_CODE = 'sales.payment_exceeds_balance';

interface Operation {
    key: string;
    /** La lectura de la venta sobre la que se pidió. */
    generation: number;
    request: (sale: Sale) => Observable<Sale>;
    result: AsyncSubject<Sale>;
}

/**
 * La venta en pantalla y la cola de sus operaciones, que se envían de a una; cada respuesta reemplaza la venta
 * (RU-05-06). Cada operación devuelve un observable con su resultado, que termina sin valor si no se envió.
 * Vive lo que la pantalla.
 */
@Injectable()
export class SaleStore implements OnDestroy {
    private readonly api = inject(SalesApi);
    private readonly notifier = inject(Notifier);
    private readonly queue = new Subject<Operation>();
    private readonly loads = new Subject<void>();
    private readonly current = signal<Sale | undefined>(undefined);
    private readonly failure = signal<ApiError | null>(null);
    private readonly keys = signal<ReadonlySet<string>>(new Set());
    private id = 0;
    private generation = 0;

    /** `undefined` mientras se lee. */
    readonly sale = this.current.asReadonly();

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

    addItem(menuItemId: number): Observable<Sale> {
        return this.run(`add:${menuItemId}`, (sale) => this.api.addItem(sale.id, { menuItemId, quantity: 1, notes: null }));
    }

    updateItem(itemId: number, data: SaleItemData & { version: string }): Observable<Sale> {
        return this.run(`item:${itemId}`, (sale) => this.api.updateItem(sale.id, itemId, data));
    }

    removeItem(itemId: number): Observable<Sale> {
        return this.run(`item:${itemId}`, (sale) => this.api.removeItem(sale.id, itemId));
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

    private run(key: string, request: Operation['request']): Observable<Sale> {
        if (!this.current() || this.isPending(key)) {
            return EMPTY;
        }

        const result = new AsyncSubject<Sale>();

        this.keys.update((keys) => new Set(keys).add(key));
        this.queue.next({ key, request, result, generation: this.generation });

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
                    if (operation.generation === this.generation) {
                        this.current.set(updated);
                    }

                    operation.result.next(updated);
                }),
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

        const outdated = OUTDATED_CODES.includes(error.code) || error.code === STALE_BALANCE_CODE;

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

        return this.api.get(this.id).pipe(
            tap((sale) => {
                if (generation === this.generation) {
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
