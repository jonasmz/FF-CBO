import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { Combo } from '@/app/features/catalog/combos/combos-api';
import { Category } from '@/app/features/catalog/categories/categories-api';
import { MenuItem } from '@/app/features/catalog/menu-items/menu-items-api';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { SaleStore } from './sale-store';

/** Sin distinguir mayúsculas ni tildes. */
function normalize(text: string): string {
    return text
        .normalize('NFD')
        .replace(/\p{Diacritic}/gu, '')
        .toLowerCase();
}

/** Combos y productos ofrecidos, por categoría y con buscador. Tocar uno pide uno más (RU-05-05, RU-12-02). */
@Component({
    selector: 'app-product-selector',
    imports: [FormsModule, ButtonModule, InputTextModule, MoneyPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<label for="productSearch" class="sr-only">Buscar producto</label>
        <input pInputText id="productSearch" type="search" autocomplete="off" placeholder="Buscar por nombre o código" class="w-full min-h-[44px] mb-4" [ngModel]="search()" (ngModelChange)="search.set($event)" />

        <div class="flex flex-wrap gap-2 mb-4" role="group" aria-label="Categorías">
            <p-button label="Todas" styleClass="min-h-[44px]" [outlined]="categoryId() !== null" [ariaPressed]="categoryId() === null" (onClick)="categoryId.set(null)" />
            @if (combos().length > 0) {
                <p-button label="Combos" styleClass="min-h-[44px]" [outlined]="categoryId() !== 'combos'" [ariaPressed]="categoryId() === 'combos'" (onClick)="categoryId.set('combos')" />
            }
            @for (category of offeredCategories(); track category.id) {
                <p-button [label]="category.name" styleClass="min-h-[44px]" [outlined]="categoryId() !== category.id" [ariaPressed]="categoryId() === category.id" (onClick)="categoryId.set(category.id)" />
            }
        </div>

        @if (combosBlocked() && visibleCombos().length > 0) {
            <p id="combosBlocked" class="text-muted-color mt-0">Los combos no se combinan con descuentos: quite el descuento para agregarlos.</p>
        }

        <ul class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-2 xl:grid-cols-3 gap-3 list-none p-0 m-0">
            @for (combo of visibleCombos(); track combo.id) {
                @let adding = store.isPending('combo:' + combo.id);
                <li>
                    <button
                        type="button"
                        class="w-full h-full min-h-[5.5rem] flex flex-col items-start justify-between gap-2 p-3 text-left rounded-xl border-2 border-primary bg-transparent text-color cursor-pointer hover:bg-emphasis aria-disabled:cursor-not-allowed aria-disabled:opacity-60"
                        [attr.aria-disabled]="adding || combosBlocked()"
                        [attr.aria-describedby]="combosBlocked() ? 'combosBlocked' : null"
                        [attr.aria-busy]="adding"
                        (click)="pickCombo(combo)"
                    >
                        <span class="font-medium break-words">{{ combo.name }}</span>
                        <span class="flex w-full items-center justify-between gap-2">
                            <span class="flex flex-wrap items-baseline gap-x-2">
                                <span class="font-semibold">{{ combo.finalPrice | money }}</span>
                                <s class="text-muted-color text-sm"><span class="sr-only">Precio de lista </span>{{ combo.listPrice | money }}</s>
                            </span>
                            <i class="pi" [class]="adding ? 'pi-spin pi-spinner' : 'pi-plus'" aria-hidden="true"></i>
                        </span>
                    </button>
                </li>
            }
            @for (product of visible(); track product.id) {
                @let pending = store.isPending('add:' + product.id);
                <li>
                    <button
                        type="button"
                        class="w-full h-full min-h-[5.5rem] flex flex-col items-start justify-between gap-2 p-3 text-left rounded-xl border-2 border-surface bg-transparent text-color cursor-pointer hover:bg-emphasis aria-disabled:cursor-wait aria-disabled:opacity-60"
                        [attr.aria-disabled]="pending"
                        [attr.aria-busy]="pending"
                        (click)="pick(product)"
                    >
                        <span class="font-medium break-words">{{ product.name }}</span>
                        <span class="flex w-full items-center justify-between gap-2">
                            <span>{{ product.price | money }}</span>
                            <i class="pi" [class]="pending ? 'pi-spin pi-spinner' : 'pi-plus'" aria-hidden="true"></i>
                        </span>
                    </button>
                </li>
            }
        </ul>
        @if (visible().length === 0 && visibleCombos().length === 0) {
            <p class="text-center text-muted-color py-4">{{ products().length ? 'Ningún producto coincide con la búsqueda.' : 'No hay productos ofrecidos.' }}</p>
        }`
})
export class ProductSelector {
    protected readonly store = inject(SaleStore);

    readonly products = input.required<MenuItem[]>();

    readonly categories = input.required<Category[]>();

    /** Los que se ofrecen. */
    readonly combos = input.required<Combo[]>();

    /** La venta tiene descuentos (RU-12-06). */
    readonly combosBlocked = input(false);

    readonly picked = output<MenuItem>();

    readonly comboPicked = output<Combo>();

    protected readonly search = signal('');

    /** Solo las categorías con algún producto ofrecido. */
    protected readonly offeredCategories = computed(() => this.categories().filter((category) => this.products().some((product) => product.categoryId === category.id)));

    /** La categoría elegida o los combos; vuelve a todas si desaparece al releer el catálogo. */
    protected readonly categoryId = linkedSignal<{ categories: Category[]; combos: boolean }, number | 'combos' | null>({
        source: () => ({ categories: this.offeredCategories(), combos: this.combos().length > 0 }),
        computation: ({ categories, combos }, previous) => {
            if (previous?.value === 'combos') {
                return combos ? 'combos' : null;
            }

            return categories.find((category) => category.id === previous?.value)?.id ?? null;
        }
    });

    protected readonly visible = computed(() => {
        const term = normalize(this.search().trim());
        const categoryId = this.categoryId();

        return this.products().filter((product) => (categoryId === null || product.categoryId === categoryId) && normalize(`${product.name} ${product.sku ?? ''}`).includes(term));
    });

    protected readonly visibleCombos = computed(() => {
        const term = normalize(this.search().trim());
        const categoryId = this.categoryId();

        return categoryId === null || categoryId === 'combos' ? this.combos().filter((combo) => normalize(combo.name).includes(term)) : [];
    });

    /** El botón en curso no se deshabilita, para no perder el foco del teclado; se ignora el toque repetido. */
    protected pick(product: MenuItem): void {
        if (!this.store.isPending('add:' + product.id)) {
            this.picked.emit(product);
        }
    }

    protected pickCombo(combo: Combo): void {
        if (!this.combosBlocked() && !this.store.isPending('combo:' + combo.id)) {
            this.comboPicked.emit(combo);
        }
    }
}
