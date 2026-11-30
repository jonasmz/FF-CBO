import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { MessageModule } from '@openng/optimus-ui/message';
import { TagModule } from '@openng/optimus-ui/tag';
import { exhaustMap, filter, fromEvent, map, timer } from 'rxjs';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashState } from '@/app/core/cash/cash-state';
import { CashApi } from '@/app/features/cash/cash-api';
import { AdjustmentsApi } from '@/app/features/reversals/adjustments-api';
import { RefundsApi } from '@/app/features/reversals/refunds-api';
import { SalesApi } from '@/app/features/sales/sales-api';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { sumAmounts } from '@/app/shared/money/money';
import { StateView } from '@/app/shared/state-view/state-view';
import { HealthApi } from './health-api';

const CHECK_EVERY_MS = 10_000;

/** Solo interesa el total del listado, no sus elementos. */
const COUNT_ONLY = { page: 1, pageSize: 1 };

/**
 * Estado actual de la operación, según el rol (RU-08-04 y RU-08-05, SF-10). Se lee al entrar y al volver a la
 * pestaña (RU-08-06); lo reservado a ADMIN no se pide con otro rol.
 */
@Component({
    selector: 'app-home',
    imports: [RouterLink, ButtonModule, MessageModule, TagModule, DateTimePipe, MoneyPipe, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="max-w-5xl">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Inicio</h1>
            <div role="status">
                @switch (available()) {
                    @case (true) {
                        <p-message severity="success" icon="pi pi-check-circle">API disponible</p-message>
                    }
                    @case (false) {
                        <p-message severity="error" icon="pi pi-times-circle">API no disponible</p-message>
                    }
                    @default {
                        <p-message severity="secondary" icon="pi pi-spinner pi-spin">Comprobando la API…</p-message>
                    }
                }
            </div>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
            <section class="card mb-0! flex flex-col gap-4" aria-labelledby="homeCash">
                <h2 id="homeCash" class="text-xl! m-0!">Caja</h2>
                <app-state-view class="grow" [loading]="cash.session() === undefined" [error]="cash.error()" (retry)="cash.reset()">
                    @if (cash.session(); as session) {
                        <p-tag severity="success" value="Abierta" />
                        <p class="mt-3 mb-0 text-muted-color">Desde el {{ session.openedAt | dateTime }}</p>
                    } @else if (cash.session() === null) {
                        <p-tag severity="secondary" value="Cerrada" />
                    }
                </app-state-view>
                <div>
                    <p-button [attr.tabindex]="-1" label="Ir a la caja" icon="pi pi-wallet" [outlined]="true" styleClass="min-h-[44px]" routerLink="/cash" />
                </div>
            </section>

            <section class="card mb-0! flex flex-col gap-4" aria-labelledby="homeSales">
                <h2 id="homeSales" class="text-xl! m-0!">Ventas abiertas</h2>
                <app-state-view class="grow" [loading]="!sales.hasValue()" [error]="sales.error()" (retry)="sales.reload()">
                    @if (sales.hasValue()) {
                        <dl class="grid grid-cols-2 gap-4 m-0">
                            <div>
                                <dt class="text-muted-color">Cantidad</dt>
                                <dd class="m-0 text-2xl font-medium">{{ sales.value().count }}</dd>
                            </div>
                            <div>
                                <dt class="text-muted-color">Saldo pendiente</dt>
                                <dd class="m-0 text-2xl font-medium">{{ sales.value().balance | money }}</dd>
                            </div>
                        </dl>
                    }
                </app-state-view>
                <div class="flex flex-wrap gap-2">
                    <p-button [attr.tabindex]="-1" label="Ver las abiertas" icon="pi pi-receipt" [outlined]="true" styleClass="min-h-[44px]" routerLink="/sales" [queryParams]="{ status: 'OPEN' }" />
                    <p-button [attr.tabindex]="-1" label="Ir al salón" icon="pi pi-th-large" styleClass="min-h-[44px]" routerLink="/floor" />
                </div>
            </section>

            @if (isAdmin()) {
                <section class="card mb-0! flex flex-col gap-4 md:col-span-2" aria-labelledby="homeSummary">
                    <h2 id="homeSummary" class="text-xl! m-0!">Resumen de la caja abierta</h2>
                    @if (cash.session() === null) {
                        <p class="m-0 text-muted-color">La caja está cerrada.</p>
                    } @else if (cash.error()) {
                        <p class="m-0 text-muted-color">No se pudo leer el estado de la caja.</p>
                    } @else {
                        <app-state-view [loading]="!summary.hasValue()" [error]="summary.error()" (retry)="summary.reload()">
                            @if (summary.hasValue()) {
                                <dl class="grid grid-cols-1 sm:grid-cols-2 gap-4 m-0">
                                    <div>
                                        <dt class="text-muted-color">Efectivo esperado</dt>
                                        <dd class="m-0 text-2xl font-medium">{{ summary.value().cash.expectedAmount | money }}</dd>
                                    </div>
                                    <div>
                                        <dt class="text-muted-color">Resultado de ventas</dt>
                                        <dd class="m-0 text-2xl font-medium">{{ summary.value().salesResult.netAmount | money }}</dd>
                                    </div>
                                </dl>
                            }
                        </app-state-view>
                    }
                    @if (sessionId(); as id) {
                        <div>
                            <p-button [attr.tabindex]="-1" label="Ver el arqueo" icon="pi pi-chart-bar" [outlined]="true" styleClass="min-h-[44px]" [routerLink]="['/cash/sessions', id]" />
                        </div>
                    }
                </section>

                <section class="card mb-0! flex flex-col gap-4" aria-labelledby="homeAdjustments">
                    <h2 id="homeAdjustments" class="text-xl! m-0!">Ajustes pendientes</h2>
                    <app-state-view class="grow" [loading]="!adjustments.hasValue()" [error]="adjustments.error()" (retry)="adjustments.reload()">
                        @if (adjustments.hasValue()) {
                            <p class="m-0 text-2xl font-medium">{{ adjustments.value() }}</p>
                        }
                    </app-state-view>
                    <div>
                        <p-button [attr.tabindex]="-1" label="Ver los ajustes" icon="pi pi-undo" [outlined]="true" styleClass="min-h-[44px]" routerLink="/reversals" [queryParams]="{ tab: 'adjustments', status: 'PENDING' }" />
                    </div>
                </section>

                <section class="card mb-0! flex flex-col gap-4" aria-labelledby="homeRefunds">
                    <h2 id="homeRefunds" class="text-xl! m-0!">Reintegros pendientes</h2>
                    <app-state-view class="grow" [loading]="!refunds.hasValue()" [error]="refunds.error()" (retry)="refunds.reload()">
                        @if (refunds.hasValue()) {
                            <p class="m-0 text-2xl font-medium">{{ refunds.value() }}</p>
                        }
                    </app-state-view>
                    <div>
                        <p-button [attr.tabindex]="-1" label="Ver los reintegros" icon="pi pi-undo" [outlined]="true" styleClass="min-h-[44px]" routerLink="/reversals" [queryParams]="{ tab: 'refunds', status: 'PENDING' }" />
                    </div>
                </section>
            }
        </div>
    </div>`
})
export class Home {
    private readonly health = inject(HealthApi);
    private readonly salesApi = inject(SalesApi);
    private readonly cashApi = inject(CashApi);
    private readonly adjustmentsApi = inject(AdjustmentsApi);
    private readonly refundsApi = inject(RefundsApi);
    private readonly user = inject(SessionStore).user;
    protected readonly cash = inject(CashState);

    protected readonly available = toSignal(timer(0, CHECK_EVERY_MS).pipe(exhaustMap(() => this.health.isReady())));

    protected readonly isAdmin = computed(() => this.user()?.role === 'ADMIN');

    /** La sesión de caja abierta, si la hay. */
    protected readonly sessionId = computed(() => this.cash.session()?.id);

    protected readonly sales = rxResource({
        stream: () => this.salesApi.openSales().pipe(map((sales) => ({ count: sales.length, balance: sumAmounts(sales.map((sale) => sale.balanceAmount)) })))
    });

    // Sin parámetros no se pide nada.
    protected readonly summary = rxResource({
        params: () => (this.isAdmin() ? this.sessionId() : undefined),
        stream: ({ params }) => this.cashApi.summary(params)
    });

    protected readonly adjustments = rxResource({
        params: () => this.isAdmin() || undefined,
        stream: () => this.adjustmentsApi.list(COUNT_ONLY, 'PENDING').pipe(map((page) => page.total))
    });

    protected readonly refunds = rxResource({
        params: () => this.isAdmin() || undefined,
        stream: () => this.refundsApi.list(COUNT_ONLY, 'PENDING').pipe(map((page) => page.total))
    });

    constructor() {
        // La caja se relee sola (RU-04-02).
        fromEvent(document, 'visibilitychange')
            .pipe(
                filter(() => document.visibilityState === 'visible'),
                takeUntilDestroyed()
            )
            .subscribe(() => [this.sales, this.summary, this.adjustments, this.refunds].forEach((resource) => resource.reload()));
    }
}
