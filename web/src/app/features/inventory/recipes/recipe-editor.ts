import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormArray, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { MessageModule } from '@openng/optimus-ui/message';
import { SelectModule } from '@openng/optimus-ui/select';
import { map, tap } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { MenuItemsApi } from '@/app/features/catalog/menu-items/menu-items-api';
import { applyFieldErrors } from '@/app/shared/field-error/apply-field-errors';
import { FieldError } from '@/app/shared/field-error/field-error';
import { StateView } from '@/app/shared/state-view/state-view';
import { Ingredient, IngredientsApi } from '../ingredients/ingredients-api';
import { Recipe, RecipeItem, RecipesApi } from './recipes-api';

type Row = FormGroup<{ ingredientId: FormControl<number | null>; quantityRequired: FormControl<number | null> }>;

interface Option {
    value: number;
    label: string;
}

/** Una receta no repite ingredientes (RU-07-04). */
function uniqueIngredients(rows: AbstractControl): ValidationErrors | null {
    const ids = (rows as FormArray<Row>).controls.map((row) => row.controls.ingredientId.value).filter((id) => id !== null);

    return new Set(ids).size < ids.length ? { duplicateIngredient: true } : null;
}

function newRow(item?: RecipeItem): Row {
    return new FormGroup({
        ingredientId: new FormControl<number | null>(item?.ingredientId ?? null, Validators.required),
        quantityRequired: new FormControl<number | null>(item?.quantityRequired ?? null, [Validators.required, Validators.min(0.0001), Validators.max(9999999999.9999)])
    });
}

/** Receta de un producto: se edita y se guarda completa (RU-07-03). */
@Component({
    selector: 'app-recipe-editor',
    imports: [ReactiveFormsModule, RouterLink, ButtonModule, InputNumberModule, MessageModule, SelectModule, FieldError, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="max-w-4xl">
        <app-state-view [loading]="loading()" [error]="error()" (retry)="reload()">
            @if (!loading()) {
                <section class="card" aria-labelledby="recipeTitle">
                    <div class="flex flex-wrap items-center justify-between gap-4 mb-2">
                        <h1 id="recipeTitle" class="text-2xl! m-0!">Receta de {{ menuItem.value()?.name }}</h1>
                        <p-button [attr.tabindex]="-1" label="Productos" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" routerLink="/catalog/menu-items" />
                    </div>
                    <p class="text-muted-color">Lo que consume una unidad vendida. Sin ingredientes, el producto no consume stock.</p>

                    <form [formGroup]="form" (ngSubmit)="save()" class="flex flex-col gap-4" novalidate>
                        @if (failure(); as message) {
                            <p-message severity="error" role="alert">{{ message }}</p-message>
                        }

                        @for (row of rows.controls; track row; let index = $index) {
                            <div [formGroup]="row" class="grid grid-cols-[1fr_auto] md:grid-cols-[2fr_1fr_auto] gap-3 items-start border-b border-surface pb-4">
                                <div class="col-span-2 md:col-span-1">
                                    <label [for]="'recipeIngredient' + index" class="block font-medium mb-2">Ingrediente</label>
                                    <p-select
                                        [inputId]="'recipeIngredient' + index"
                                        formControlName="ingredientId"
                                        [options]="optionsFor(row.controls.ingredientId.value)"
                                        placeholder="Elegir ingrediente"
                                        [filter]="true"
                                        filterBy="label"
                                        appendTo="body"
                                        styleClass="w-full min-h-[44px] items-center"
                                    />
                                    <app-field-error [control]="row.controls.ingredientId" />
                                    @if (isRepeated(index)) {
                                        <small class="block mt-1 text-red-700 dark:text-red-400" role="alert">El ingrediente ya está en la receta.</small>
                                    } @else if (isInactive(row.controls.ingredientId.value)) {
                                        <small class="block mt-1 text-red-700 dark:text-red-400" role="alert">El ingrediente está inactivo: quítelo para guardar.</small>
                                    }
                                </div>

                                <div>
                                    <label [for]="'recipeQuantity' + index" class="block font-medium mb-2">Cantidad{{ unitSuffix(row.controls.ingredientId.value) }}</label>
                                    <p-inputnumber [inputId]="'recipeQuantity' + index" formControlName="quantityRequired" mode="decimal" locale="es-AR" [maxFractionDigits]="4" styleClass="w-full" inputStyleClass="w-full min-h-[44px]" />
                                    <app-field-error [control]="row.controls.quantityRequired" />
                                </div>

                                <p-button
                                    icon="pi pi-trash"
                                    severity="danger"
                                    [text]="true"
                                    [rounded]="true"
                                    ariaLabel="Quitar ingrediente"
                                    title="Quitar"
                                    class="mt-8"
                                    styleClass="min-h-[44px] min-w-[44px]"
                                    [disabled]="submitting()"
                                    (onClick)="remove(index)"
                                />
                            </div>
                        } @empty {
                            <p class="text-center text-muted-color py-4 m-0">Sin receta.</p>
                        }

                        <div class="flex flex-wrap justify-between gap-2">
                            <p-button label="Agregar ingrediente" icon="pi pi-plus" [outlined]="true" styleClass="min-h-[44px]" [disabled]="submitting()" (onClick)="add()" />
                            <p-button type="submit" label="Guardar receta" styleClass="min-h-[44px]" [loading]="submitting()" [disabled]="submitting() || recipe.isLoading()" />
                        </div>
                    </form>
                </section>
            }
        </app-state-view>
    </div>`
})
export class RecipeEditor {
    private readonly menuItems = inject(MenuItemsApi);
    private readonly ingredientsApi = inject(IngredientsApi);
    private readonly recipes = inject(RecipesApi);
    private readonly notifier = inject(Notifier);

    private readonly id = toSignal(inject(ActivatedRoute).paramMap.pipe(map((params) => Number(params.get('menuItemId')))), { requireSync: true });

    protected readonly rows = new FormArray<Row>([], uniqueIngredients);
    protected readonly form = new FormGroup({ items: this.rows });

    protected readonly menuItem = rxResource({ params: () => this.id(), stream: ({ params }) => this.menuItems.get(params) });

    private readonly ingredients = rxResource({ stream: () => this.ingredientsApi.all() });

    protected readonly recipe = rxResource({ params: () => this.id(), stream: ({ params }) => this.recipes.get(params).pipe(tap((recipe) => this.fill(recipe))) });

    protected readonly error = computed(() => this.menuItem.error() ?? this.ingredients.error() ?? this.recipe.error());

    protected readonly loading = computed(() => !this.menuItem.hasValue() || !this.ingredients.hasValue() || !this.recipe.hasValue());

    private readonly byId = computed(() => new Map<number, Ingredient>((this.ingredients.hasValue() ? this.ingredients.value() : []).map((ingredient) => [ingredient.id, ingredient])));

    /** Solo los activos (RU-07-04). */
    private readonly activeOptions = computed<Option[]>(() => [...this.byId().values()].filter((ingredient) => ingredient.isActive).map((ingredient) => ({ value: ingredient.id, label: ingredient.name })));

    /** Para una línea con un ingrediente inactivo, que además debe poder mostrarlo. */
    private readonly inactiveOptions = computed(
        () => new Map([...this.byId().values()].filter((ingredient) => !ingredient.isActive).map((ingredient) => [ingredient.id, [...this.activeOptions(), { value: ingredient.id, label: `${ingredient.name} (inactivo)` }]]))
    );

    protected readonly submitting = signal(false);
    protected readonly failure = signal<string | null>(null);

    protected optionsFor(id: number | null): Option[] {
        return (id === null ? undefined : this.inactiveOptions().get(id)) ?? this.activeOptions();
    }

    protected isInactive(id: number | null): boolean {
        return id !== null && this.byId().get(id)?.isActive === false;
    }

    /** Señala la segunda aparición y las siguientes. */
    protected isRepeated(index: number): boolean {
        const id = this.rows.at(index).controls.ingredientId.value;

        return id !== null && this.rows.controls.findIndex((row) => row.controls.ingredientId.value === id) < index;
    }

    protected unitSuffix(id: number | null): string {
        const unit = id === null ? undefined : this.byId().get(id)?.baseUnit;

        return unit ? ` (${unit})` : '';
    }

    protected add(): void {
        this.rows.push(newRow());
    }

    protected remove(index: number): void {
        this.rows.removeAt(index);
        this.failure.set(null);
    }

    protected reload(): void {
        this.menuItem.reload();
        this.ingredients.reload();
        this.recipe.reload();
    }

    protected save(): void {
        if (this.submitting() || this.recipe.isLoading()) {
            return;
        }

        if (this.form.invalid || this.rows.controls.some((row) => this.isInactive(row.controls.ingredientId.value))) {
            this.form.markAllAsTouched();
            return;
        }

        this.submitting.set(true);
        this.failure.set(null);

        // Los validadores garantizan que cada línea está completa.
        const items = this.rows.getRawValue().map((row) => ({ ingredientId: row.ingredientId!, quantityRequired: row.quantityRequired! }));

        this.recipes.set(this.id(), items).subscribe({
            next: (recipe) => {
                this.submitting.set(false);
                this.fill(recipe);
                this.notifier.success(recipe.items.length > 0 ? 'Receta guardada' : 'Receta quitada', this.menuItem.value()?.name ?? '');
            },
            error: (error: ApiError) => {
                this.submitting.set(false);
                this.showFailure(error);
            }
        });
    }

    private fill(recipe: Recipe): void {
        this.rows.clear();
        recipe.items.forEach((item) => this.rows.push(newRow(item)));
    }

    private showFailure(error: ApiError): void {
        if (error.isUnavailable) {
            // El aviso ya lo mostró el interceptor. No se sabe si se guardó: se vuelve a leer (RU-G-05).
            this.recipe.reload();
        } else if (Object.keys(error.fieldErrors).length > 0) {
            this.failure.set(applyFieldErrors(this.form, error).join(' ') || null);
        } else {
            this.failure.set(error.message);

            // Un ingrediente se desactivó o ya no existe: conserva lo escrito y actualiza las opciones.
            if (error.code === 'ingredients.inactive' || error.status === 404) {
                this.ingredients.reload();
            }
        }
    }
}
