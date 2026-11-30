import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, forkJoin, map, of, switchMap } from 'rxjs';
import { Page } from '@/app/core/api/page';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashState } from '@/app/core/cash/cash-state';
import { DiningTable, TablesApi } from '@/app/features/catalog/tables/tables-api';
import { UsersApi } from '@/app/features/identity/users/users-api';
import { Sale, SalesApi } from '@/app/features/sales/sales-api';
import { Confirm } from '@/app/shared/confirm/confirm';
import { ReversalStatus } from '../adjustments-api';

export type StatusFilter = ReversalStatus | 'ALL';

/** Una solicitud con lo que se muestra de su venta (RU-06-11). */
export interface RequestRow<T> {
    request: T;
    sale: Sale;
    saleName: string;
    /** Solo ADMIN puede consultar los usuarios. */
    requester: string | null;
}

/** Lo común a las bandejas de ajustes y de reintegros. */
@Injectable({ providedIn: 'root' })
export class InboxSupport {
    private readonly salesApi = inject(SalesApi);
    private readonly tablesApi = inject(TablesApi);
    private readonly usersApi = inject(UsersApi);
    private readonly session = inject(SessionStore);
    private readonly cash = inject(CashState);
    private readonly confirm = inject(Confirm);
    private readonly router = inject(Router);

    /** Completa cada solicitud con su venta, la mesa y, para ADMIN, quién la pidió. */
    describe<T extends { saleId: number; createdByUserId: number }>(source: Observable<Page<T>>): Observable<Page<RequestRow<T>>> {
        return source.pipe(
            switchMap((page) => {
                const saleIds = [...new Set(page.items.map((request) => request.saleId))];

                if (saleIds.length === 0) {
                    return of({ items: [], total: page.total });
                }

                return forkJoin({
                    sales: forkJoin(saleIds.map((id) => this.salesApi.get(id))),
                    tables: this.tablesApi.all(),
                    users: this.session.user()?.role === 'ADMIN' ? this.usersApi.all() : of([])
                }).pipe(
                    map(({ sales, tables, users }) => ({
                        total: page.total,
                        items: page.items.map((request) => {
                            // Se pidió la venta de cada solicitud de la página.
                            const sale = sales.find((candidate) => candidate.id === request.saleId)!;

                            return { request, sale, saleName: saleName(sale, tables), requester: users.find((user) => user.id === request.createdByUserId)?.email ?? null };
                        })
                    }))
                );
            })
        );
    }

    /** Sin caja abierta no se corrige una venta completada: se avisa y se ofrece abrirla (RU-06-09). */
    async offerCash(): Promise<void> {
        this.cash.reload();

        const accepted = await this.confirm.ask({
            header: 'La caja está cerrada',
            message: 'Para confirmar una corrección de una venta completada, primero hay que abrir la caja. ¿Ir a abrirla?',
            acceptLabel: 'Abrir caja'
        });

        if (accepted) {
            void this.router.navigate(['/cash']);
        }
    }
}

function saleName(sale: Sale, tables: DiningTable[]): string {
    if (sale.saleType === 'DIRECT') {
        return 'Venta directa';
    }

    const table = tables.find((candidate) => candidate.id === sale.tableId);

    return table ? `Mesa ${table.tableNumber}` : 'Venta de mesa';
}
