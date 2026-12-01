import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { map } from 'rxjs';
import { PageRequest } from '@/app/core/api/page';
import { AppSettings } from '@/app/core/settings/app-settings';
import { DateTimePipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateView } from '@/app/shared/state-view/state-view';
import { IngredientsApi, StockMovementType } from './ingredients-api';
import { ManualMovement, StockMovementDialog } from './stock-movement-dialog';

const TYPE_LABELS: Record<StockMovementType, string> = {
    PURCHASE: 'Compra',
    SALE: 'Venta',
    WASTE: 'Merma',
    ADJUSTMENT: 'Ajuste',
    RETURN: 'Reposición'
};

/** Stock de un ingrediente, su historial (RU-07-08), mermas y ajustes. */
@Component({
    selector: 'app-ingredient-detail',
    imports: [RouterLink, ButtonModule, TagModule, DateTimePipe, QuantityPipe, PagedTable, StateView, StockMovementDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-state-view [loading]="!ingredient.hasValue()" [error]="ingredient.error()" (retry)="ingredient.reload()">
        @if (ingredient.hasValue()) {
            @let item = ingredient.value();

            <section class="card" aria-labelledby="ingredientTitle">
                <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                    <div class="flex items-center gap-3">
                        <h1 id="ingredientTitle" class="text-2xl! m-0!">{{ item.name }}</h1>
                        <p-tag [value]="item.isActive ? 'Activo' : 'Inactivo'" [severity]="item.isActive ? 'success' : 'secondary'" />
                    </div>
                    <div class="flex flex-wrap gap-2">
                        <p-button [attr.tabindex]="-1" label="Ingredientes" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" routerLink="/inventory/ingredients" />
                        <p-button label="Merma" icon="pi pi-trash" severity="danger" [outlined]="true" styleClass="min-h-[44px]" [disabled]="!item.isActive" (onClick)="recording.set('WASTE')" />
                        <p-button label="Ajuste" icon="pi pi-sliders-h" styleClass="min-h-[44px]" [disabled]="!item.isActive" (onClick)="recording.set('ADJUSTMENT')" />
                    </div>
                </div>

                <dl class="grid grid-cols-1 sm:grid-cols-2 gap-6 m-0">
                    <div>
                        <dt class="text-muted-color">Stock</dt>
                        <dd class="m-0 text-xl font-medium" [class.text-red-700]="item.stockQuantity < 0" [class.dark:text-red-400]="item.stockQuantity < 0">
                            {{ item.stockQuantity | quantity: 4 }} {{ item.baseUnit }}
                            @if (item.stockQuantity < 0) {
                                <p-tag value="Negativo" severity="danger" styleClass="ml-2" />
                            }
                        </dd>
                    </div>
                    <div>
                        <dt class="text-muted-color">Costo por {{ item.baseUnit }} ({{ currency() }})</dt>
                        <dd class="m-0 text-xl font-medium">{{ item.unitPrice | quantity: 4 }}</dd>
                    </div>
                </dl>

                @if (!item.isActive) {
                    <p class="text-muted-color mb-0">Un ingrediente inactivo no admite mermas ni ajustes.</p>
                }
            </section>

            <section class="card" aria-labelledby="movementsTitle">
                <h2 id="movementsTitle" class="text-xl! mt-0!">Movimientos</h2>
                <app-paged-table [source]="source()" emptyMessage="Todavía no hay movimientos.">
                    <ng-template #columns>
                        <tr>
                            <th>Fecha</th>
                            <th>Tipo</th>
                            <th class="text-right!">Cantidad ({{ item.baseUnit }})</th>
                            <th class="text-right!">Costo ({{ currency() }})</th>
                            <th>Motivo</th>
                        </tr>
                    </ng-template>
                    <ng-template #row let-movement>
                        <tr>
                            <td class="whitespace-nowrap">{{ movement.occurredAt | dateTime }}</td>
                            <td>{{ typeLabel(movement.movementType) }}</td>
                            <td class="text-right! whitespace-nowrap font-medium" [class.text-red-700]="movement.quantityDelta < 0" [class.dark:text-red-400]="movement.quantityDelta < 0">
                                {{ movement.quantityDelta > 0 ? '+' : '' }}{{ movement.quantityDelta | quantity: 4 }}
                            </td>
                            <td class="text-right! whitespace-nowrap">{{ movement.unitCost === null ? '—' : (movement.unitCost | quantity: 4) }}</td>
                            <td class="wrap-anywhere">{{ movement.reason ?? '—' }}</td>
                        </tr>
                    </ng-template>
                </app-paged-table>
            </section>

            @if (recording(); as kind) {
                <app-stock-movement-dialog [ingredient]="item" [kind]="kind" (saved)="onRecorded()" (outdated)="onRecorded()" (closed)="recording.set(null)" />
            }
        }
    </app-state-view>`
})
export class IngredientDetail {
    private readonly api = inject(IngredientsApi);

    protected readonly currency = inject(AppSettings).currency;

    private readonly id = toSignal(inject(ActivatedRoute).paramMap.pipe(map((params) => Number(params.get('id')))), { requireSync: true });

    protected readonly ingredient = rxResource({ params: () => this.id(), stream: ({ params }) => this.api.get(params) });

    /** `null` con el diálogo cerrado. */
    protected readonly recording = signal<ManualMovement | null>(null);

    private readonly revision = signal(0);

    // Una fuente nueva vuelve a la primera página, donde queda el movimiento recién registrado.
    protected readonly source = computed(() => {
        this.revision();
        const id = this.id();

        return (request: PageRequest) => this.api.movements(id, request);
    });

    protected typeLabel(type: StockMovementType): string {
        return TYPE_LABELS[type];
    }

    /** Vuelve a leer el stock y el historial. */
    protected onRecorded(): void {
        this.recording.set(null);
        this.ingredient.reload();
        this.revision.update((value) => value + 1);
    }
}
