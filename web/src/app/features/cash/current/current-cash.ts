import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TagModule } from '@openng/optimus-ui/tag';
import { CashState } from '@/app/core/cash/cash-state';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { CashEntries } from './cash-entries';
import { OpenCashForm } from './open-cash-form';

/** La sesión abierta o, con la caja cerrada, su apertura (RU-04-01). */
@Component({
    selector: 'app-current-cash',
    imports: [TagModule, DateTimePipe, MoneyPipe, StateView, CashEntries, OpenCashForm],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card max-w-5xl">
            <h1 class="text-2xl!">Caja actual</h1>

            <app-state-view [loading]="cash.session() === undefined" [error]="cash.error()" (retry)="cash.reset()">
                @if (cash.session(); as session) {
                    <p-tag severity="success" value="Abierta" />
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
                    <app-open-cash-form />
                }
            </app-state-view>
        </div>

        @if (cash.session(); as session) {
            <app-cash-entries class="block max-w-5xl" [sessionId]="session.id" />
        }`
})
export class CurrentCash {
    protected readonly cash = inject(CashState);
}
