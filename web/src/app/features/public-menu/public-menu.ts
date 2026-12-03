import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { debounceTime } from 'rxjs';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { AppSettings } from '@/app/core/settings/app-settings';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { CartStore, MAX_QUANTITY } from './cart-store';
import { PublicMenuApi } from './public-menu-api';

/** Catálogo abierto con búsqueda y filtro por categoría, y un pedido para mostrar al mozo. No envía nada a la API. */
@Component({
    selector: 'app-public-menu',
    imports: [ReactiveFormsModule, ButtonModule, InputTextModule, MoneyPipe, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<main class="max-w-6xl mx-auto p-4">
        <header class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-3xl! m-0!">{{ settings.name() }} · Carta</h1>
            <a href="#pedido" class="font-medium">Mi pedido ({{ cart.count() }})</a>
        </header>

        <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
            <section class="lg:col-span-2" aria-label="Carta">
                <label for="menuSearch" class="block font-medium mb-2">Buscar por nombre</label>
                <input pInputText id="menuSearch" type="search" autocomplete="off" [formControl]="search" class="w-full min-h-[44px] mb-4" placeholder="Ej.: hamburguesa" />

                <div class="flex flex-wrap gap-2 mb-4" role="group" aria-label="Categorías">
                    <p-button label="Todas" size="small" [outlined]="categoryId() !== null" styleClass="min-h-[44px]" [attr.aria-pressed]="categoryId() === null" (onClick)="categoryId.set(null)" />
                    @for (category of categories.hasValue() ? categories.value() : []; track category.id) {
                        <p-button [label]="category.name" size="small" [outlined]="categoryId() !== category.id" styleClass="min-h-[44px]" [attr.aria-pressed]="categoryId() === category.id" (onClick)="categoryId.set(category.id)" />
                    }
                </div>

                <app-state-view [loading]="items.isLoading()" [error]="items.error()" [empty]="items.hasValue() && items.value().length === 0" emptyMessage="No hay productos que coincidan." (retry)="items.reload()">
                    <ul class="grid grid-cols-1 sm:grid-cols-2 gap-4 list-none p-0 m-0">
                        @for (item of items.hasValue() ? items.value() : []; track item.id) {
                            <li class="border border-surface rounded-border p-4 flex flex-col gap-2">
                                <div class="flex justify-between gap-2">
                                    <strong>{{ item.name }}</strong>
                                    <span class="whitespace-nowrap">{{ item.price | money }}</span>
                                </div>
                                @if (item.description) {
                                    <small class="text-muted-color">{{ item.description }}</small>
                                }
                                <div class="mt-auto">
                                    <p-button [label]="cart.quantityOf(item.id) > 0 ? 'Agregar otro (' + cart.quantityOf(item.id) + ')' : 'Agregar al pedido'" icon="pi pi-plus" size="small" styleClass="min-h-[44px]" [disabled]="cart.quantityOf(item.id) >= max" (onClick)="cart.add(item)" />
                                </div>
                            </li>
                        }
                    </ul>
                </app-state-view>
            </section>

            <aside id="pedido" class="border border-surface rounded-border p-4 h-fit lg:sticky lg:top-4" aria-label="Mi pedido">
                <h2 class="text-xl! mt-0!">Mi pedido</h2>
                <p class="text-muted-color text-sm">Es solo para que no olvides lo que querés: no se envía. Mostráselo al mozo.</p>

                @if (cart.lines().length === 0) {
                    <p class="text-muted-color">Todavía no agregaste nada.</p>
                } @else {
                    <ul class="list-none p-0 m-0 flex flex-col gap-3">
                        @for (line of cart.lines(); track line.menuItemId) {
                            <li class="flex items-center justify-between gap-2">
                                <div>
                                    {{ line.name }}
                                    <small class="block text-muted-color">{{ line.price | money }} c/u</small>
                                </div>
                                <div class="flex items-center gap-1">
                                    <p-button icon="pi pi-minus" [text]="true" [rounded]="true" styleClass="min-h-[44px] min-w-[44px]" [ariaLabel]="'Quitar uno de ' + line.name" (onClick)="cart.setQuantity(line.menuItemId, line.quantity - 1)" />
                                    <span class="min-w-6 text-center" aria-live="polite">{{ line.quantity }}</span>
                                    <p-button icon="pi pi-plus" [text]="true" [rounded]="true" styleClass="min-h-[44px] min-w-[44px]" [ariaLabel]="'Agregar uno de ' + line.name" [disabled]="line.quantity >= max" (onClick)="cart.setQuantity(line.menuItemId, line.quantity + 1)" />
                                </div>
                            </li>
                        }
                    </ul>
                    <div class="flex justify-between font-semibold text-lg mt-4 pt-4 border-t border-surface">
                        <span>Total estimado</span>
                        <span>{{ cart.total() | money }}</span>
                    </div>
                    <p-button label="Vaciar pedido" icon="pi pi-trash" severity="secondary" [outlined]="true" styleClass="mt-4 min-h-[44px]" (onClick)="cart.clear()" />
                }
            </aside>
        </div>
    </main>`
})
export class PublicMenu {
    private readonly api = inject(PublicMenuApi);

    protected readonly settings = inject(AppSettings);
    protected readonly cart = inject(CartStore);
    protected readonly max = MAX_QUANTITY;

    protected readonly search = new FormControl('', { nonNullable: true });
    protected readonly categoryId = signal<number | null>(null);

    private readonly text = toSignal(this.search.valueChanges.pipe(debounceTime(250)), { initialValue: '' });

    protected readonly categories = rxResource({ stream: () => this.api.categories() });

    protected readonly items = rxResource({
        params: computed(() => ({ categoryId: this.categoryId(), text: this.text() })),
        stream: ({ params }) => this.api.items(params.categoryId, params.text)
    });
}
