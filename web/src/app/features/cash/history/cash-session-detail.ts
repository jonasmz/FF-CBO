import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TableModule } from '@openng/optimus-ui/table';
import { TagModule } from '@openng/optimus-ui/tag';
import { map } from 'rxjs';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashApi } from '../cash-api';
import { reconcileSession } from './session-reconciliation';

/**
 * Datos y resumen de una sesión, con los importes de la API (RU-04-06, RU-G-02). El efectivo y el resultado de
 * ventas van por separado (RU-04-07). ADMIN ve cualquier sesión; CASHIER, solo la abierta.
 */
@Component({
    selector: 'app-cash-session-detail',
    imports: [RouterLink, ButtonModule, TableModule, TagModule, DateTimePipe, MoneyPipe, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="max-w-5xl">
        <div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4">
                <h1 class="text-2xl! m-0!">Detalle de caja</h1>
                <div class="flex flex-wrap gap-2">
                    <p-button [attr.tabindex]="-1" [label]="isAdmin() ? 'Historial' : 'Caja actual'" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" [routerLink]="isAdmin() ? '/cash/sessions' : '/cash'" />
                    <p-button label="Actualizar" icon="pi pi-refresh" [outlined]="true" styleClass="min-h-[44px]" [disabled]="summary.isLoading()" (onClick)="summary.reload()" />
                </div>
            </div>
        </div>

        <app-state-view [loading]="summary.isLoading()" [error]="summary.error()" (retry)="summary.reload()">
            @if (summary.hasValue()) {
                @let data = summary.value();
                @let session = data.session;

                <section class="card" aria-labelledby="sessionTitle">
                    <div class="flex items-center gap-3 mb-4">
                        <h2 id="sessionTitle" class="text-xl! m-0!">Sesión</h2>
                        <p-tag [value]="session.status === 'OPEN' ? 'Abierta' : 'Cerrada'" [severity]="session.status === 'OPEN' ? 'success' : 'secondary'" />
                    </div>
                    <dl class="grid grid-cols-1 sm:grid-cols-2 gap-6 m-0">
                        <div>
                            <dt class="text-muted-color">Apertura</dt>
                            <dd class="m-0 text-xl font-medium">{{ session.openedAt | dateTime }}</dd>
                        </div>
                        @if (session.status === 'CLOSED') {
                            <div>
                                <dt class="text-muted-color">Cierre</dt>
                                <dd class="m-0 text-xl font-medium">{{ session.closedAt | dateTime }}</dd>
                            </div>
                        }
                    </dl>
                </section>

                @let reconciled = reconciliation();

                <section class="card" aria-labelledby="reconciliationTitle">
                    <div class="flex items-center gap-3 mb-4">
                        <h2 id="reconciliationTitle" class="text-xl! m-0!">Resumen de la sesión</h2>
                        @if (reconciled) {
                            <p-tag [value]="reconciled.difference === 0 ? 'Coincide' : 'Con diferencia'" [severity]="reconciled.difference === 0 ? 'success' : 'warn'" />
                        }
                    </div>
                    <dl class="m-0 flex flex-col gap-3">
                        <div class="flex justify-between gap-4">
                            <dt>Ventas</dt>
                            <dd class="m-0 whitespace-nowrap">{{ data.salesResult.salesAmount | money }}</dd>
                        </div>
                        <div class="flex justify-between gap-4">
                            <dt>Anulaciones</dt>
                            <dd class="m-0 whitespace-nowrap">{{ data.salesResult.productVoidsAmount | money }}</dd>
                        </div>
                        <div class="flex justify-between gap-4">
                            <dt>Cortesías</dt>
                            <dd class="m-0 whitespace-nowrap">{{ data.salesResult.courtesiesAmount | money }}</dd>
                        </div>
                        <div class="flex justify-between gap-4">
                            <dt>Reintegros</dt>
                            <dd class="m-0 whitespace-nowrap">{{ data.salesResult.refundsAmount | money }}</dd>
                        </div>
                        <div class="flex justify-between gap-4 border-t border-surface pt-3 text-xl font-medium">
                            <dt>Resultado de ventas</dt>
                            <dd class="m-0 whitespace-nowrap">{{ data.salesResult.netAmount | money }}</dd>
                        </div>
                        @for (method of data.paymentMethods; track method.paymentMethodId) {
                            <div class="flex justify-between gap-4">
                                <dt>Cobrado con {{ method.name }} (neto de devoluciones)</dt>
                                <dd class="m-0 whitespace-nowrap">{{ method.netAmount | money }}</dd>
                            </div>
                        }
                        @if (reconciled) {
                            <div class="flex justify-between gap-4 border-t border-surface pt-3 text-xl font-medium">
                                <dt>Total cobrado</dt>
                                <dd class="m-0 whitespace-nowrap">{{ reconciled.collected | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4 font-medium">
                                <dt>Diferencia (resultado de ventas − total cobrado)</dt>
                                <dd class="m-0 whitespace-nowrap">{{ reconciled.difference | money }}</dd>
                            </div>
                        }
                    </dl>
                    <p class="text-muted-color mb-0">
                        La diferencia no es un error de caja: son ventas completadas con saldo o cobradas en otra caja, y cobros de ventas que siguen abiertas. Con saldo se ven en
                        <a routerLink="/sales" [queryParams]="{ status: 'DEBT' }">ventas con deuda</a>.
                    </p>
                </section>

                <div class="grid grid-cols-1 lg:grid-cols-2 gap-8 mb-8">
                    <section class="card mb-0!" aria-labelledby="cashTitle">
                        <h2 id="cashTitle" class="text-xl! mt-0!">Efectivo</h2>
                        <dl class="m-0 flex flex-col gap-3">
                            <div class="flex justify-between gap-4">
                                <dt>Monto inicial</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.cash.openingAmount | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4">
                                <dt>Cobros en efectivo</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.cash.paymentsAmount | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4">
                                <dt>Devoluciones en efectivo (restan)</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.cash.refundsAmount | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4">
                                <dt>Movimientos netos</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.cash.manualNetAmount | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4 border-t border-surface pt-3 text-xl font-medium">
                                <dt>Efectivo esperado</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.cash.expectedAmount | money }}</dd>
                            </div>
                            @if (session.status === 'CLOSED') {
                                <div class="flex justify-between gap-4">
                                    <dt>Contado</dt>
                                    <dd class="m-0 whitespace-nowrap">{{ session.countedClosingAmount | money }}</dd>
                                </div>
                                <div class="flex justify-between gap-4 font-medium">
                                    <dt>Diferencia</dt>
                                    <dd class="m-0 whitespace-nowrap" [class.text-red-700]="(session.differenceAmount ?? 0) < 0" [class.dark:text-red-400]="(session.differenceAmount ?? 0) < 0">
                                        {{ (session.differenceAmount ?? 0) > 0 ? '+' : '' }}{{ session.differenceAmount | money }}
                                    </dd>
                                </div>
                            }
                        </dl>
                    </section>

                    <section class="card mb-0!" aria-labelledby="salesTitle">
                        <h2 id="salesTitle" class="text-xl! mt-0!">Resultado de ventas</h2>
                        <dl class="m-0 flex flex-col gap-3">
                            <div class="flex justify-between gap-4">
                                <dt>Ventas</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.salesResult.salesAmount | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4">
                                <dt>Anulaciones</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.salesResult.productVoidsAmount | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4">
                                <dt>Cortesías</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.salesResult.courtesiesAmount | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4">
                                <dt>Reintegros</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.salesResult.refundsAmount | money }}</dd>
                            </div>
                            <div class="flex justify-between gap-4 border-t border-surface pt-3 text-xl font-medium">
                                <dt>Resultado</dt>
                                <dd class="m-0 whitespace-nowrap">{{ data.salesResult.netAmount | money }}</dd>
                            </div>
                        </dl>
                        <p class="text-muted-color mb-0">No tiene por qué coincidir con el efectivo: una venta puede cobrarse en una caja y completarse en otra, o quedar con saldo.</p>
                    </section>
                </div>

                <section class="card" aria-labelledby="methodsTitle">
                    <h2 id="methodsTitle" class="text-xl! mt-0!">Totales por medio de pago</h2>
                    <p-table [value]="data.paymentMethods">
                        <ng-template #header>
                            <tr>
                                <th>Medio</th>
                                <th>Código</th>
                                <th class="text-right!">Cobros</th>
                                <th class="text-right!">Devoluciones</th>
                                <th class="text-right!">Neto</th>
                            </tr>
                        </ng-template>
                        <ng-template #body let-method>
                            <tr>
                                <td>{{ method.name }}</td>
                                <td>{{ method.code }}</td>
                                <td class="text-right! whitespace-nowrap">{{ method.paymentsAmount | money }}</td>
                                <td class="text-right! whitespace-nowrap">{{ method.refundsAmount | money }}</td>
                                <td class="text-right! whitespace-nowrap font-medium">{{ method.netAmount | money }}</td>
                            </tr>
                        </ng-template>
                        <ng-template #emptymessage>
                            <tr>
                                <td colspan="5" class="text-center! text-muted-color">No hubo cobros ni devoluciones.</td>
                            </tr>
                        </ng-template>
                    </p-table>
                </section>

                <section class="card" aria-labelledby="movementsTitle">
                    <h2 id="movementsTitle" class="text-xl! mt-0!">Movimientos manuales</h2>
                    <dl class="grid grid-cols-1 sm:grid-cols-3 gap-6 m-0">
                        <div>
                            <dt class="text-muted-color">Ingresos</dt>
                            <dd class="m-0 text-xl font-medium">{{ data.manualMovements.cashInAmount | money }}</dd>
                        </div>
                        <div>
                            <dt class="text-muted-color">Egresos</dt>
                            <dd class="m-0 text-xl font-medium">{{ data.manualMovements.cashOutAmount | money }}</dd>
                        </div>
                        <div>
                            <dt class="text-muted-color">Neto</dt>
                            <dd class="m-0 text-xl font-medium">{{ data.manualMovements.netAmount | money }}</dd>
                        </div>
                    </dl>
                </section>
            }
        </app-state-view>
    </div>`
})
export class CashSessionDetail {
    private readonly api = inject(CashApi);
    private readonly user = inject(SessionStore).user;
    protected readonly isAdmin = computed(() => this.user()?.role === 'ADMIN');

    private readonly id = toSignal(inject(ActivatedRoute).paramMap.pipe(map((params) => Number(params.get('id')))), { requireSync: true });

    protected readonly summary = rxResource({ params: () => this.id(), stream: ({ params }) => this.api.summary(params) });

    protected readonly reconciliation = computed(() => (this.summary.hasValue() ? reconcileSession(this.summary.value()) : null));
}
