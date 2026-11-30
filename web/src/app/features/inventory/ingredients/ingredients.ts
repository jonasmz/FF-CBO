import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { TableModule } from '@openng/optimus-ui/table';
import { TagModule } from '@openng/optimus-ui/tag';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Confirm } from '@/app/shared/confirm/confirm';
import { QuantityPipe } from '@/app/shared/format/format.pipes';
import { StateChange } from '@/app/shared/state-change/state-change';
import { StateView } from '@/app/shared/state-view/state-view';
import { IngredientDialog } from './ingredient-dialog';
import { Ingredient, IngredientsApi } from './ingredients-api';

@Component({
    selector: 'app-ingredients',
    imports: [RouterLink, ButtonModule, InputTextModule, TableModule, TagModule, QuantityPipe, StateView, IngredientDialog],
    providers: [StateChange],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Ingredientes</h1>
                <p-button label="Nuevo ingrediente" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-state-view [loading]="!ingredients.hasValue()" [error]="ingredients.error()" (retry)="ingredients.reload()">
                <input pInputText type="search" [value]="search()" (input)="search.set($any($event.target).value)" placeholder="Buscar por nombre" aria-label="Buscar por nombre" autocomplete="off" class="w-full md:w-1/3 mb-4" />

                <p-table [value]="filtered()" [paginator]="true" [rows]="20" [rowsPerPageOptions]="[10, 20, 50, 100]" [showCurrentPageReport]="true" currentPageReportTemplate="{first} a {last} de {totalRecords}">
                    <ng-template #header>
                        <tr>
                            <th>Nombre</th>
                            <th class="text-right!">Stock</th>
                            <th>Unidad</th>
                            <th class="text-right!">Costo ({{ currency() }})</th>
                            <th>Estado</th>
                            <th class="text-right!">Acciones</th>
                        </tr>
                    </ng-template>
                    <ng-template #body let-item>
                        <tr>
                            <td [class.text-muted-color]="!item.isActive">{{ item.name }}</td>
                            <td class="text-right! whitespace-nowrap font-medium" [class.text-red-700]="item.stockQuantity < 0" [class.dark:text-red-400]="item.stockQuantity < 0">
                                @if (item.stockQuantity < 0) {
                                    <i class="pi pi-exclamation-triangle mr-2" role="img" aria-label="Stock negativo" title="Stock negativo"></i>
                                }
                                {{ item.stockQuantity | quantity: 4 }}
                            </td>
                            <td [class.text-muted-color]="!item.isActive">{{ item.baseUnit }}</td>
                            <td class="text-right! whitespace-nowrap" [class.text-muted-color]="!item.isActive">{{ item.unitPrice | quantity: 4 }}</td>
                            <td>
                                <p-tag [value]="item.isActive ? 'Activo' : 'Inactivo'" [severity]="item.isActive ? 'success' : 'secondary'" />
                            </td>
                            <td>
                                <div class="flex justify-end gap-1">
                                    <p-button [attr.tabindex]="-1" icon="pi pi-history" [text]="true" [rounded]="true" [ariaLabel]="'Movimientos de ' + item.name" title="Movimientos, merma y ajuste" [routerLink]="[item.id]" />
                                    <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar ' + item.name" title="Editar" [disabled]="state.changing()" (onClick)="open(item)" />
                                    @if (item.isActive) {
                                        <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar ' + item.name" title="Desactivar" [disabled]="state.changing()" (onClick)="deactivate(item)" />
                                    } @else {
                                        <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true" [ariaLabel]="'Activar ' + item.name" title="Activar" [disabled]="state.changing()" (onClick)="setActive(item, true)" />
                                    }
                                </div>
                            </td>
                        </tr>
                    </ng-template>
                    <ng-template #emptymessage>
                        <tr>
                            <td colspan="6" class="text-center! text-muted-color">No hay ingredientes para mostrar.</td>
                        </tr>
                    </ng-template>
                </p-table>
            </app-state-view>
        </div>

        @if (editing(); as dialog) {
            <app-ingredient-dialog [ingredient]="dialog.ingredient" (saved)="onSaved(dialog.ingredient, $event)" (outdated)="close(true)" (closed)="close(false)" />
        }`
})
export class Ingredients {
    private readonly api = inject(IngredientsApi);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);
    protected readonly state = inject(StateChange);

    protected readonly currency = inject(AppSettings).currency;

    protected readonly ingredients = rxResource({ stream: () => this.api.all() });

    protected readonly search = signal('');

    /** El filtro se aplica sobre la lista completa (RU-07-09). */
    protected readonly filtered = computed(() => {
        const items = this.ingredients.hasValue() ? this.ingredients.value() : [];
        const search = this.search().trim().toLocaleLowerCase('es-AR');

        return search ? items.filter((item) => item.name.toLocaleLowerCase('es-AR').includes(search)) : items;
    });

    /** `null` con el diálogo cerrado; `ingredient: null` para un alta. */
    protected readonly editing = signal<{ ingredient: Ingredient | null } | null>(null);

    protected open(ingredient: Ingredient | null): void {
        this.editing.set({ ingredient });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);

        if (reload) {
            this.ingredients.reload();
        }
    }

    protected onSaved(previous: Ingredient | null, ingredient: Ingredient): void {
        this.notifier.success(previous ? 'Ingrediente guardado' : 'Ingrediente creado', ingredient.name);
        this.close(true);
    }

    protected async deactivate(ingredient: Ingredient): Promise<void> {
        const accepted = await this.confirm.ask({
            header: 'Desactivar ingrediente',
            message: `«${ingredient.name}» no admitirá recetas, compras ni movimientos manuales nuevos. ¿Desactivar este ingrediente?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(ingredient, false);
        }
    }

    protected setActive(ingredient: Ingredient, isActive: boolean): void {
        const { id, name, baseUnit, unitPrice, version } = ingredient;

        this.state.apply(this.api.update(id, { name, baseUnit, unitPrice, isActive, version }), { summary: isActive ? 'Ingrediente activado' : 'Ingrediente desactivado', detail: name }, () => this.ingredients.reload());
    }
}
