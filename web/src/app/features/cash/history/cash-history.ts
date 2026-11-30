import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { PageRequest } from '@/app/core/api/page';
import { DateTimePipe, MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { CashApi } from '../cash-api';

/** Sesiones de caja, de la más reciente a la más antigua. Solo ADMIN. */
@Component({
    selector: 'app-cash-history',
    imports: [RouterLink, ButtonModule, TagModule, DateTimePipe, MoneyPipe, PagedTable],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <h1 class="text-2xl!">Historial de cajas</h1>

        <app-paged-table [source]="source" emptyMessage="Todavía no hay sesiones de caja.">
            <ng-template #columns>
                <tr>
                    <th>Apertura</th>
                    <th>Cierre</th>
                    <th>Estado</th>
                    <th class="text-right!">Monto inicial</th>
                    <th class="text-right!">Diferencia</th>
                    <th class="text-right!">Detalle</th>
                </tr>
            </ng-template>
            <ng-template #row let-session>
                <tr>
                    <td>{{ session.openedAt | dateTime }}</td>
                    <td>{{ (session.closedAt | dateTime) || '—' }}</td>
                    <td>
                        <p-tag [value]="session.status === 'OPEN' ? 'Abierta' : 'Cerrada'" [severity]="session.status === 'OPEN' ? 'success' : 'secondary'" />
                    </td>
                    <td class="text-right! whitespace-nowrap">{{ session.openingAmount | money }}</td>
                    <td class="text-right! whitespace-nowrap font-medium" [class.text-red-700]="session.differenceAmount < 0" [class.dark:text-red-400]="session.differenceAmount < 0">
                        {{ session.differenceAmount === null ? '—' : (session.differenceAmount > 0 ? '+' : '') + (session.differenceAmount | money) }}
                    </td>
                    <td>
                        <div class="flex justify-end">
                            <p-button
                                [attr.tabindex]="-1"
                                icon="pi pi-eye"
                                [text]="true"
                                [rounded]="true"
                                styleClass="min-h-[44px] min-w-[44px]"
                                [ariaLabel]="'Ver la caja abierta el ' + (session.openedAt | dateTime)"
                                title="Ver detalle"
                                [routerLink]="['/cash/sessions', session.id]"
                            />
                        </div>
                    </td>
                </tr>
            </ng-template>
        </app-paged-table>
    </div>`
})
export class CashHistory {
    private readonly api = inject(CashApi);

    protected readonly source = (request: PageRequest) => this.api.sessions(request);
}
