import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { debounceTime } from 'rxjs';
import { AppSettings } from '@/app/core/settings/app-settings';
import { LayoutService } from '@/app/layout/service/layout.service';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { CartStore, MAX_QUANTITY } from './cart-store';
import { ComboCarousel } from './combo-carousel';
import { PublicMenuApi } from './public-menu-api';

/**
 * Carta pública: tarjetas con imagen, búsqueda por nombre, categorías, modo claro/oscuro y un pedido para
 * mostrar al mozo. El pedido vive en el navegador: nada se envía a la API.
 */
@Component({
    selector: 'app-public-menu',
    imports: [ReactiveFormsModule, MoneyPipe, StateView, ComboCarousel],
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { '(document:keydown.escape)': 'open.set(false)' },
    styleUrl: './public-menu.css',
    template: `<div class="min-h-screen bg-[#f9f5f0] text-[#444] dark:bg-[#15110f] dark:text-stone-300">
        <header class="sticky top-0 z-20 bg-white dark:bg-[#1c1613] shadow-[0_4px_30px_rgba(0,0,0,0.14)]">
            <div class="max-w-6xl mx-auto px-4 h-[72px] flex items-center justify-between gap-3">
                <a href="/menu" class="flex items-center gap-3 no-underline">
                    <span class="size-11 rounded-full bg-gradient-to-br from-[#e8281a] to-[#f6a623] text-white flex items-center justify-center shadow-lg"><i class="pi pi-shop text-lg" aria-hidden="true"></i></span>
                    <span class="display text-2xl font-bold leading-none text-[#1a1a1a] dark:text-white">{{ firstName() }}<span class="text-[var(--brand)]">{{ lastName() }}</span></span>
                </a>
                <div class="flex items-center gap-2">
                    <button type="button" class="size-11 rounded-full border border-stone-200 dark:border-stone-700 hover:bg-stone-100 dark:hover:bg-stone-800 flex items-center justify-center cursor-pointer bg-transparent text-inherit" [attr.aria-label]="layout.isDarkTheme() ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro'" (click)="layout.toggleDarkMode()">
                        <i class="pi" [class.pi-sun]="layout.isDarkTheme()" [class.pi-moon]="!layout.isDarkTheme()" aria-hidden="true"></i>
                    </button>
                    <button type="button" class="h-11 px-5 rounded-md bg-[var(--brand)] hover:bg-[var(--brand-dark)] text-white text-sm font-medium flex items-center gap-2 cursor-pointer border-0 transition-colors" aria-haspopup="dialog" (click)="open.set(true)">
                        <i class="pi pi-shopping-bag" aria-hidden="true"></i>
                        Mi pedido
                        @if (cart.count() > 0) {
                            <span class="min-w-6 h-6 px-1 rounded-full bg-white text-[var(--brand)] text-xs font-bold flex items-center justify-center">{{ cart.count() }}</span>
                        }
                    </button>
                </div>
            </div>
        </header>

        <main class="max-w-6xl mx-auto px-4 py-14">
            <!-- Si no hay combos o falla su lectura, la carta se muestra igual. -->
            @if (combos.hasValue() && combos.value().length > 0) {
                <app-combo-carousel [combos]="combos.value()" class="mb-12 -mt-8" />
            }

            <div class="text-center mb-8">
                <span class="script text-2xl text-[var(--brand)]">Lo que se está cocinando</span>
                <h1 class="display text-4xl! md:text-5xl! font-bold! m-0! mt-1! text-[#1a1a1a]! dark:text-white!">Nuestra deliciosa <span class="text-[var(--brand)]">Carta</span></h1>
                <div class="h-1 w-[58px] rounded mx-auto mt-4 bg-gradient-to-r from-[#e8281a] to-[#f6a623]"></div>
                <p class="mt-4 mb-0 text-sm text-stone-500 dark:text-stone-400">Armá tu pedido y mostráselo al mozo: no hace falta recordar nada.</p>
            </div>

            <div class="relative max-w-md mx-auto mb-6">
                <i class="pi pi-search absolute left-4 top-1/2 -translate-y-1/2 text-stone-400" aria-hidden="true"></i>
                <label for="menuSearch" class="sr-only">Buscar por nombre</label>
                <input id="menuSearch" type="search" autocomplete="off" [formControl]="search" placeholder="Buscar por nombre…" class="w-full h-12 pl-11 pr-4 rounded-full border border-stone-200 dark:border-stone-700 bg-white dark:bg-[#1c1613] text-inherit text-sm focus:outline-2 focus:outline-[var(--brand)]" />
            </div>

            <nav class="flex flex-wrap justify-center gap-2 mb-8" aria-label="Categorías">
                @for (tab of tabs(); track tab.id) {
                    <button type="button" class="h-10 px-5 rounded-full border-2 border-[var(--brand)] text-sm font-medium cursor-pointer transition-all" [class]="categoryId() === tab.id ? 'bg-[var(--brand)] text-white shadow-[0_5px_18px_rgba(232,40,26,0.24)]' : 'bg-white dark:bg-transparent text-[var(--brand)] hover:bg-[var(--brand)] hover:text-white'" [attr.aria-pressed]="categoryId() === tab.id" (click)="categoryId.set(tab.id)">{{ tab.name }}</button>
                }
            </nav>

            <app-state-view [loading]="items.isLoading()" [error]="items.error()" [empty]="items.hasValue() && items.value().length === 0" emptyMessage="No encontramos productos con ese nombre." (retry)="items.reload()">
                <ul class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6 list-none p-0 m-0">
                    @for (item of items.hasValue() ? items.value() : []; track item.id) {
                        <li class="group rounded-[18px] overflow-hidden bg-white dark:bg-[#221b18] shadow-[0_4px_22px_rgba(0,0,0,0.07)] hover:shadow-[0_12px_34px_rgba(0,0,0,0.14)] hover:-translate-y-1 transition-all duration-300 flex flex-col">
                            <div class="h-56 bg-gradient-to-br from-[#fde7d9] to-[#fbd3a4] dark:from-[#2b211c] dark:to-[#1c1613] overflow-hidden">
                                @if (item.imageUrl) {
                                    <img [src]="item.imageUrl" [alt]="item.name" width="640" height="480" loading="lazy" class="w-full h-full object-cover group-hover:scale-110 transition-transform duration-500" />
                                } @else {
                                    <div class="w-full h-full flex items-center justify-center text-[var(--accent)]/60" aria-hidden="true"><i class="pi pi-image text-5xl"></i></div>
                                }
                            </div>
                            <div class="p-5 flex flex-col gap-1 grow">
                                <span class="text-[11px] font-semibold uppercase tracking-wider text-[var(--accent)]">{{ categoryName(item.categoryId) }}</span>
                                <h2 class="display text-lg! font-bold! m-0! text-[#1a1a1a]! dark:text-white!">{{ item.name }}</h2>
                                <p class="m-0 text-[13px] leading-relaxed text-stone-500 dark:text-stone-400">{{ item.description || 'Consultá con el mozo.' }}</p>
                                <div class="mt-auto pt-4 flex items-center justify-between">
                                    <span class="display text-xl font-bold text-[var(--brand)]">{{ item.price | money }}</span>
                                    @if (cart.quantityOf(item.id) === 0) {
                                        <button type="button" class="size-9 rounded-full bg-[var(--brand)] hover:bg-[var(--brand-dark)] hover:scale-110 transition-all text-white cursor-pointer border-0 flex items-center justify-center" [attr.aria-label]="'Agregar ' + item.name + ' al pedido'" (click)="cart.add(item)"><i class="pi pi-plus text-sm" aria-hidden="true"></i></button>
                                    } @else {
                                        <div class="inline-flex items-center gap-1 rounded-full bg-[var(--brand)] text-white">
                                            <button type="button" class="size-9 rounded-full bg-transparent border-0 text-white cursor-pointer" [attr.aria-label]="'Quitar uno de ' + item.name" (click)="cart.setQuantity(item.id, cart.quantityOf(item.id) - 1)"><i class="pi pi-minus text-xs" aria-hidden="true"></i></button>
                                            <span class="min-w-5 text-center text-sm font-semibold" aria-live="polite">{{ cart.quantityOf(item.id) }}</span>
                                            <button type="button" class="size-9 rounded-full bg-transparent border-0 text-white cursor-pointer disabled:opacity-40" [attr.aria-label]="'Agregar uno de ' + item.name" [disabled]="cart.quantityOf(item.id) >= max" (click)="cart.add(item)"><i class="pi pi-plus text-xs" aria-hidden="true"></i></button>
                                        </div>
                                    }
                                </div>
                            </div>
                        </li>
                    }
                </ul>
            </app-state-view>
        </main>

        @if (open()) {
            <div class="fixed inset-0 z-30 bg-black/50" aria-hidden="true" (click)="open.set(false)"></div>
            <aside class="fixed z-40 top-0 right-0 h-full w-full max-w-md bg-[#f9f5f0] dark:bg-[#1c1613] text-[#444] dark:text-stone-300 shadow-2xl flex flex-col" role="dialog" aria-modal="true" aria-labelledby="orderTitle">
                <div class="flex items-center justify-between p-5 bg-white dark:bg-[#221b18] shadow-sm">
                    <h2 id="orderTitle" class="display text-2xl! font-bold! m-0! text-[#1a1a1a]! dark:text-white!">Mi <span class="text-[var(--brand)]">pedido</span></h2>
                    <button type="button" class="size-11 rounded-full bg-transparent border-0 text-inherit cursor-pointer hover:bg-stone-100 dark:hover:bg-stone-800" aria-label="Cerrar" (click)="open.set(false)"><i class="pi pi-times" aria-hidden="true"></i></button>
                </div>

                <div class="grow overflow-y-auto p-5">
                    <p class="mt-0 text-sm text-stone-500 dark:text-stone-400">Esto es solo para que recuerdes lo que querés: el pedido <strong>no se envía</strong>. Mostráselo al mozo.</p>
                    @if (cart.lines().length === 0) {
                        <p class="text-center text-stone-500 py-10">Todavía no agregaste nada.</p>
                    } @else {
                        <ul class="list-none p-0 m-0 flex flex-col gap-3">
                            @for (line of cart.lines(); track line.menuItemId) {
                                <li class="flex items-center justify-between gap-3 rounded-xl bg-white dark:bg-[#221b18] p-3 shadow-sm">
                                    <div class="min-w-0">
                                        <div class="display font-bold text-[#1a1a1a] dark:text-white">{{ line.name }}</div>
                                        <small class="text-stone-500">{{ line.price | money }} c/u</small>
                                    </div>
                                    <div class="flex items-center gap-1 shrink-0">
                                        <button type="button" class="size-9 rounded-full bg-transparent border border-[var(--brand)] text-[var(--brand)] cursor-pointer" [attr.aria-label]="'Quitar uno de ' + line.name" (click)="cart.setQuantity(line.menuItemId, line.quantity - 1)"><i class="pi pi-minus text-xs" aria-hidden="true"></i></button>
                                        <span class="min-w-7 text-center font-semibold" aria-live="polite">{{ line.quantity }}</span>
                                        <button type="button" class="size-9 rounded-full bg-[var(--brand)] border-0 text-white cursor-pointer disabled:opacity-40" [attr.aria-label]="'Agregar uno de ' + line.name" [disabled]="line.quantity >= max" (click)="cart.setQuantity(line.menuItemId, line.quantity + 1)"><i class="pi pi-plus text-xs" aria-hidden="true"></i></button>
                                    </div>
                                </li>
                            }
                        </ul>
                    }
                </div>

                @if (cart.lines().length > 0) {
                    <div class="p-5 bg-white dark:bg-[#221b18] shadow-[0_-4px_20px_rgba(0,0,0,0.06)]">
                        <div class="flex justify-between items-center mb-4">
                            <span class="font-medium">Total estimado</span>
                            <span class="display text-2xl font-bold text-[var(--brand)]">{{ cart.total() | money }}</span>
                        </div>
                        <button type="button" class="w-full h-11 rounded-md bg-transparent border-2 border-[var(--brand)] text-[var(--brand)] font-medium cursor-pointer hover:bg-[var(--brand)] hover:text-white transition-colors" (click)="cart.clear()"><i class="pi pi-trash mr-2" aria-hidden="true"></i>Vaciar pedido</button>
                    </div>
                }
            </aside>
        }
    </div>`
})
export class PublicMenu {
    private readonly api = inject(PublicMenuApi);

    protected readonly settings = inject(AppSettings);
    protected readonly layout = inject(LayoutService);
    protected readonly cart = inject(CartStore);
    protected readonly max = MAX_QUANTITY;

    protected readonly open = signal(false);
    protected readonly search = new FormControl('', { nonNullable: true });
    protected readonly categoryId = signal<number | null>(null);

    private readonly text = toSignal(this.search.valueChanges.pipe(debounceTime(250)), { initialValue: '' });

    protected readonly combos = rxResource({ stream: () => this.api.combos() });

    protected readonly categories = rxResource({ stream: () => this.api.categories() });

    protected readonly tabs = computed(() => [{ id: null as number | null, name: 'Todo' }, ...(this.categories.hasValue() ? this.categories.value() : [])]);

    /** "Buena Onda": la última palabra va destacada, como el logotipo del template. */
    protected readonly firstName = computed(() => this.settings.name().split(' ').slice(0, -1).join(' '));
    protected readonly lastName = computed(() => {
        const words = this.settings.name().split(' ');

        return (words.length > 1 ? ' ' : '') + words[words.length - 1];
    });

    protected categoryName(categoryId: number): string {
        return this.categories.hasValue() ? (this.categories.value().find((category) => category.id === categoryId)?.name ?? '') : '';
    }

    protected readonly items = rxResource({
        params: computed(() => ({ categoryId: this.categoryId(), text: this.text() })),
        stream: ({ params }) => this.api.items(params.categoryId, params.text)
    });
}
