import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { debounceTime } from 'rxjs';
import { AppSettings } from '@/app/core/settings/app-settings';
import { LayoutService } from '@/app/layout/service/layout.service';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { CartStore, MAX_QUANTITY } from './cart-store';
import { PublicMenuApi } from './public-menu-api';

/**
 * Carta pública: tarjetas con imagen, búsqueda por nombre, categorías, modo claro/oscuro y un pedido para
 * mostrar al mozo. El pedido vive en el navegador: nada se envía a la API.
 */
@Component({
    selector: 'app-public-menu',
    imports: [ReactiveFormsModule, MoneyPipe, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { '(document:keydown.escape)': 'open.set(false)' },
    template: `<div class="min-h-screen bg-[#faf6f0] text-stone-800 dark:bg-[#17110e] dark:text-stone-200">
        <header class="sticky top-0 z-20 backdrop-blur bg-[#faf6f0]/90 dark:bg-[#17110e]/90 border-b border-stone-200 dark:border-stone-800">
            <div class="max-w-6xl mx-auto px-4 h-16 flex items-center justify-between gap-3">
                <a href="/menu" class="flex items-center gap-2 font-serif text-xl font-bold text-amber-800 dark:text-amber-400 no-underline">
                    <i class="pi pi-shop" aria-hidden="true"></i>
                    {{ settings.name() }}
                </a>
                <div class="flex items-center gap-2">
                    <button type="button" class="size-11 rounded-full border border-stone-300 dark:border-stone-700 hover:bg-stone-200/60 dark:hover:bg-stone-800 flex items-center justify-center cursor-pointer bg-transparent text-inherit" [attr.aria-label]="layout.isDarkTheme() ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro'" (click)="layout.toggleDarkMode()">
                        <i class="pi" [class.pi-sun]="layout.isDarkTheme()" [class.pi-moon]="!layout.isDarkTheme()" aria-hidden="true"></i>
                    </button>
                    <button type="button" class="relative h-11 px-4 rounded-full bg-amber-800 hover:bg-amber-900 dark:bg-amber-500 dark:hover:bg-amber-400 text-white dark:text-stone-900 font-medium flex items-center gap-2 cursor-pointer border-0" aria-haspopup="dialog" (click)="open.set(true)">
                        <i class="pi pi-shopping-bag" aria-hidden="true"></i>
                        Mi pedido
                        @if (cart.count() > 0) {
                            <span class="min-w-6 h-6 px-1 rounded-full bg-white/90 text-amber-900 text-sm font-bold flex items-center justify-center">{{ cart.count() }}</span>
                        }
                    </button>
                </div>
            </div>
        </header>

        <section class="bg-gradient-to-b from-amber-100/70 to-transparent dark:from-amber-950/40">
            <div class="max-w-6xl mx-auto px-4 pt-10 pb-6 text-center">
                <p class="uppercase tracking-widest text-sm text-amber-800 dark:text-amber-400 m-0">Nuestra carta</p>
                <h1 class="font-serif! text-4xl! md:text-5xl! font-bold! m-0! mt-2! text-inherit!">¿Qué se te antoja hoy?</h1>
                <p class="mt-3 mb-6 text-stone-600 dark:text-stone-400">Armá tu pedido y mostráselo al mozo: no hace falta recordar nada.</p>
                <div class="relative max-w-xl mx-auto">
                    <i class="pi pi-search absolute left-4 top-1/2 -translate-y-1/2 text-stone-500" aria-hidden="true"></i>
                    <label for="menuSearch" class="sr-only">Buscar por nombre</label>
                    <input id="menuSearch" type="search" autocomplete="off" [formControl]="search" placeholder="Buscar por nombre…" class="w-full h-12 pl-11 pr-4 rounded-full border border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-900 text-inherit focus:outline-2 focus:outline-amber-700" />
                </div>
            </div>
        </section>

        <main class="max-w-6xl mx-auto px-4 pb-16">
            <nav class="flex gap-2 overflow-x-auto py-4 -mx-4 px-4" aria-label="Categorías">
                @for (tab of tabs(); track tab.id) {
                    <button type="button" class="shrink-0 h-11 px-5 rounded-full border font-medium cursor-pointer transition-colors" [class]="categoryId() === tab.id ? 'bg-amber-800 border-amber-800 text-white dark:bg-amber-500 dark:border-amber-500 dark:text-stone-900' : 'bg-transparent border-stone-300 dark:border-stone-700 text-inherit hover:bg-stone-200/60 dark:hover:bg-stone-800'" [attr.aria-pressed]="categoryId() === tab.id" (click)="categoryId.set(tab.id)">{{ tab.name }}</button>
                }
            </nav>

            <app-state-view [loading]="items.isLoading()" [error]="items.error()" [empty]="items.hasValue() && items.value().length === 0" emptyMessage="No encontramos productos con ese nombre." (retry)="items.reload()">
                <ul class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6 list-none p-0 m-0">
                    @for (item of items.hasValue() ? items.value() : []; track item.id) {
                        <li class="group rounded-3xl overflow-hidden bg-white dark:bg-[#241b16] border border-stone-200 dark:border-stone-800 shadow-sm hover:shadow-lg transition-shadow flex flex-col">
                            <div class="aspect-[4/3] bg-gradient-to-br from-amber-100 to-amber-200 dark:from-stone-800 dark:to-stone-900 overflow-hidden">
                                @if (item.imageUrl) {
                                    <img [src]="item.imageUrl" [alt]="item.name" width="640" height="480" loading="lazy" class="w-full h-full object-cover group-hover:scale-105 transition-transform duration-500" />
                                } @else {
                                    <div class="w-full h-full flex items-center justify-center text-amber-700/50 dark:text-stone-600" aria-hidden="true"><i class="pi pi-image text-5xl"></i></div>
                                }
                            </div>
                            <div class="p-5 flex flex-col gap-2 grow">
                                <div class="flex items-start justify-between gap-3">
                                    <h2 class="font-serif! text-xl! font-bold! m-0! text-inherit!">{{ item.name }}</h2>
                                    <span class="font-bold text-amber-800 dark:text-amber-400 whitespace-nowrap">{{ item.price | money }}</span>
                                </div>
                                <p class="m-0 text-sm text-stone-600 dark:text-stone-400 line-clamp-3">{{ item.description || 'Consultá con el mozo.' }}</p>
                                <div class="mt-auto pt-3">
                                    @if (cart.quantityOf(item.id) === 0) {
                                        <button type="button" class="h-11 px-5 rounded-full bg-amber-800 hover:bg-amber-900 dark:bg-amber-500 dark:hover:bg-amber-400 text-white dark:text-stone-900 font-medium cursor-pointer border-0 flex items-center gap-2" (click)="cart.add(item)">
                                            <i class="pi pi-plus" aria-hidden="true"></i> Agregar
                                        </button>
                                    } @else {
                                        <div class="inline-flex items-center gap-1 rounded-full border border-amber-800 dark:border-amber-500">
                                            <button type="button" class="size-11 rounded-full bg-transparent border-0 text-inherit cursor-pointer" [attr.aria-label]="'Quitar uno de ' + item.name" (click)="cart.setQuantity(item.id, cart.quantityOf(item.id) - 1)"><i class="pi pi-minus" aria-hidden="true"></i></button>
                                            <span class="min-w-8 text-center font-bold" aria-live="polite">{{ cart.quantityOf(item.id) }}</span>
                                            <button type="button" class="size-11 rounded-full bg-transparent border-0 text-inherit cursor-pointer disabled:opacity-40" [attr.aria-label]="'Agregar uno de ' + item.name" [disabled]="cart.quantityOf(item.id) >= max" (click)="cart.add(item)"><i class="pi pi-plus" aria-hidden="true"></i></button>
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
            <aside class="fixed z-40 top-0 right-0 h-full w-full max-w-md bg-[#faf6f0] dark:bg-[#1f1712] text-stone-800 dark:text-stone-200 shadow-2xl flex flex-col" role="dialog" aria-modal="true" aria-labelledby="orderTitle">
                <div class="flex items-center justify-between p-5 border-b border-stone-200 dark:border-stone-800">
                    <h2 id="orderTitle" class="font-serif! text-2xl! font-bold! m-0! text-inherit!">Mi pedido</h2>
                    <button type="button" class="size-11 rounded-full bg-transparent border-0 text-inherit cursor-pointer hover:bg-stone-200/60 dark:hover:bg-stone-800" aria-label="Cerrar" (click)="open.set(false)"><i class="pi pi-times" aria-hidden="true"></i></button>
                </div>

                <div class="grow overflow-y-auto p-5">
                    <p class="mt-0 text-sm text-stone-600 dark:text-stone-400">Esto es solo para que recuerdes lo que querés: el pedido <strong>no se envía</strong>. Mostráselo al mozo.</p>
                    @if (cart.lines().length === 0) {
                        <p class="text-center text-stone-500 py-10">Todavía no agregaste nada.</p>
                    } @else {
                        <ul class="list-none p-0 m-0 flex flex-col gap-4">
                            @for (line of cart.lines(); track line.menuItemId) {
                                <li class="flex items-center justify-between gap-3">
                                    <div class="min-w-0">
                                        <div class="font-medium">{{ line.name }}</div>
                                        <small class="text-stone-500">{{ line.price | money }} c/u</small>
                                    </div>
                                    <div class="flex items-center gap-1 shrink-0">
                                        <button type="button" class="size-11 rounded-full bg-transparent border border-stone-300 dark:border-stone-700 text-inherit cursor-pointer" [attr.aria-label]="'Quitar uno de ' + line.name" (click)="cart.setQuantity(line.menuItemId, line.quantity - 1)"><i class="pi pi-minus" aria-hidden="true"></i></button>
                                        <span class="min-w-8 text-center font-bold" aria-live="polite">{{ line.quantity }}</span>
                                        <button type="button" class="size-11 rounded-full bg-transparent border border-stone-300 dark:border-stone-700 text-inherit cursor-pointer disabled:opacity-40" [attr.aria-label]="'Agregar uno de ' + line.name" [disabled]="line.quantity >= max" (click)="cart.setQuantity(line.menuItemId, line.quantity + 1)"><i class="pi pi-plus" aria-hidden="true"></i></button>
                                    </div>
                                </li>
                            }
                        </ul>
                    }
                </div>

                @if (cart.lines().length > 0) {
                    <div class="p-5 border-t border-stone-200 dark:border-stone-800">
                        <div class="flex justify-between text-lg font-bold mb-4">
                            <span>Total estimado</span>
                            <span class="text-amber-800 dark:text-amber-400">{{ cart.total() | money }}</span>
                        </div>
                        <button type="button" class="w-full h-11 rounded-full bg-transparent border border-stone-400 dark:border-stone-600 text-inherit cursor-pointer" (click)="cart.clear()"><i class="pi pi-trash mr-2" aria-hidden="true"></i>Vaciar pedido</button>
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

    protected readonly categories = rxResource({ stream: () => this.api.categories() });

    protected readonly tabs = computed(() => [{ id: null as number | null, name: 'Todo' }, ...(this.categories.hasValue() ? this.categories.value() : [])]);

    protected readonly items = rxResource({
        params: computed(() => ({ categoryId: this.categoryId(), text: this.text() })),
        stream: ({ params }) => this.api.items(params.categoryId, params.text)
    });
}
