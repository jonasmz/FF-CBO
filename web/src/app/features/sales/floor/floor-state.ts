import { Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subject, catchError, filter, forkJoin, fromEvent, map, merge, of, switchMap, timer } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { SaleSummary, SalesApi, TableOccupancy } from '../sales-api';

const REFRESH_MILLISECONDS = 15_000;

export interface FloorTable extends TableOccupancy {
    /** La venta abierta de una mesa ocupada. Puede faltar si cambió entre las dos lecturas. */
    sale: SaleSummary | null;
}

interface Reading {
    tables?: FloorTable[];
    error: ApiError | null;
}

/**
 * Mesas del salón con sus ventas abiertas. Se releen cada 15 segundos, al volver a la pestaña y a pedido
 * (RU-05-03, SF-05); gana siempre la última lectura pedida. Vive lo que la pantalla.
 */
@Injectable()
export class FloorState {
    private readonly api = inject(SalesApi);
    private readonly requests = new Subject<void>();
    private readonly current = signal<FloorTable[] | undefined>(undefined);
    private readonly failure = signal<ApiError | null>(null);

    /** `undefined` mientras no haya una lectura correcta. */
    readonly tables = this.current.asReadonly();

    /** Fallo de la última lectura; las mesas ya leídas se conservan. */
    readonly error = this.failure.asReadonly();

    constructor() {
        const visible = () => document.visibilityState === 'visible';
        // Empieza con una lectura inmediata. Con la pestaña oculta no se consulta.
        const ticks = timer(0, REFRESH_MILLISECONDS).pipe(filter((tick) => tick === 0 || visible()));
        const returns = fromEvent(document, 'visibilitychange').pipe(filter(visible));

        merge(ticks, returns, this.requests)
            .pipe(
                switchMap(() => this.read()),
                takeUntilDestroyed()
            )
            .subscribe(({ tables, error }) => {
                if (tables) {
                    this.current.set(tables);
                }

                this.failure.set(error);
            });
    }

    reload(): void {
        this.requests.next();
    }

    /** Descarta lo conocido y relee, cuando no se sabe si una operación se aplicó (RU-G-05). */
    reset(): void {
        this.current.set(undefined);
        this.failure.set(null);
        this.reload();
    }

    private read(): Observable<Reading> {
        return forkJoin({ tables: this.api.occupancy(), sales: this.api.openSales() }).pipe(
            map(({ tables, sales }): Reading => {
                const byId = new Map(sales.map((sale) => [sale.id, sale]));

                return {
                    tables: tables.map((table) => ({ ...table, sale: table.openSaleId === null ? null : (byId.get(table.openSaleId) ?? null) })),
                    error: null
                };
            }),
            catchError((error: ApiError) => of<Reading>({ error }))
        );
    }
}
