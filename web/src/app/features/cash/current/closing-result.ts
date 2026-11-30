import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { CashSession } from '@/app/core/cash/cash-session';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';

/** Arqueo de la sesión recién cerrada, con los importes de la API (RU-04-05, RU-G-02). */
@Component({
    selector: 'app-closing-result',
    imports: [DateTimePipe, MoneyPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<section class="mb-8" role="status" aria-labelledby="closingResultTitle">
        <h2 id="closingResultTitle" class="text-xl! mt-0!">Arqueo del cierre</h2>
        <p class="text-muted-color">Cerrada el {{ session().closedAt | dateTime }}.</p>
        <dl class="grid grid-cols-1 sm:grid-cols-3 gap-6 m-0">
            <div>
                <dt class="text-muted-color">Esperado</dt>
                <dd class="m-0 text-xl font-medium">{{ session().expectedClosingAmount | money }}</dd>
            </div>
            <div>
                <dt class="text-muted-color">Contado</dt>
                <dd class="m-0 text-xl font-medium">{{ session().countedClosingAmount | money }}</dd>
            </div>
            <div>
                <dt class="text-muted-color">Diferencia</dt>
                <dd class="m-0 text-xl font-medium" [class.text-red-700]="(session().differenceAmount ?? 0) < 0" [class.dark:text-red-400]="(session().differenceAmount ?? 0) < 0">
                    {{ (session().differenceAmount ?? 0) > 0 ? '+' : '' }}{{ session().differenceAmount | money }}
                </dd>
            </div>
        </dl>
    </section>`
})
export class ClosingResult {
    readonly session = input.required<CashSession>();
}
