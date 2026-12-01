import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashSession } from '@/app/core/cash/cash-session';
import { CashState } from '@/app/core/cash/cash-state';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { CashEntries } from './cash-entries';
import { CloseCashDialog } from './close-cash-dialog';
import { ClosingResult } from './closing-result';
import { OpenCashForm } from './open-cash-form';

/** La sesión abierta o, con la caja cerrada, su apertura (RU-04-01). */
@Component({
    selector: 'app-current-cash',
    imports: [RouterLink, ButtonModule, TagModule, DateTimePipe, MoneyPipe, StateView, CashEntries, CloseCashDialog, ClosingResult, OpenCashForm],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-5xl">
            <h1 class="text-2xl!">Caja actual</h1>

            <app-state-view [loading]="cash.session() === undefined" [error]="cash.error()" (retry)="cash.reset()">
                @if (cash.session(); as session) {
                    <div class="flex flex-wrap items-center justify-between gap-4">
                        <p-tag severity="success" value="Abierta" />
                        <div class="flex flex-wrap gap-2">
                            @if (isAdmin()) {
                                <p-button [attr.tabindex]="-1" label="Ver resumen" icon="pi pi-chart-bar" [outlined]="true" styleClass="min-h-[44px]" [routerLink]="['/cash/sessions', session.id]" />
                            }
                            <p-button label="Cerrar caja" icon="pi pi-lock" severity="danger" [outlined]="true" styleClass="min-h-[44px]" (onClick)="closing.set(session.id)" />
                        </div>
                    </div>
                    <dl class="grid grid-cols-1 sm:grid-cols-2 gap-6 mt-6 mb-0">
                        <div>
                            <dt class="text-muted-color">Monto inicial</dt>
                            <dd class="m-0 text-xl font-medium">{{ session.openingAmount | money }}</dd>
                        </div>
                        <div>
                            <dt class="text-muted-color">Apertura</dt>
                            <dd class="m-0 text-xl font-medium">{{ session.openedAt | dateTime }}</dd>
                        </div>
                    </dl>
                } @else if (cash.session() === null) {
                    @if (result(); as closed) {
                        <app-closing-result [session]="closed" />
                    }
                    <app-open-cash-form />
                }
            </app-state-view>
        </div>

        @if (cash.session(); as session) {
            <app-cash-entries class="block max-w-5xl" [sessionId]="session.id" />
        }

        <!-- Fuera del bloque de la sesión: una relectura no debe descartar un cierre en curso. -->
        @if (closing(); as sessionId) {
            <app-close-cash-dialog [sessionId]="sessionId" (completed)="onClosed($event)" (dismissed)="closing.set(null)" />
        }`
})
export class CurrentCash {
    protected readonly cash = inject(CashState);

    private readonly user = inject(SessionStore).user;

    /** El resumen es solo para ADMIN (RU-04-06). */
    protected readonly isAdmin = computed(() => this.user()?.role === 'ADMIN');

    /** La sesión que se está cerrando. */
    protected readonly closing = signal<number | null>(null);

    /** El último arqueo hecho en esta pantalla. */
    protected readonly result = signal<CashSession | null>(null);

    constructor() {
        // Con otra caja abierta, el arqueo anterior deja de ser el último.
        effect(() => {
            if (this.cash.session()) {
                this.result.set(null);
            }
        });
    }

    protected onClosed(session: CashSession): void {
        this.closing.set(null);
        this.result.set(session);
    }
}
