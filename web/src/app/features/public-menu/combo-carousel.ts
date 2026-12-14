import { ChangeDetectionStrategy, Component, ElementRef, afterRenderEffect, inject, input, signal, viewChild } from '@angular/core';
import { MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { sumAmounts } from '@/app/shared/money/money';
import { CartStore, MAX_QUANTITY } from './cart-store';
import { PublicCombo } from './public-menu-api';

/**
 * Combos destacados de la carta, en un carrusel que se desliza con el dedo o con las flechas. No avanza solo.
 * En el pedido, un combo lleva su id en negativo para no confundirse con un producto.
 */
@Component({
    selector: 'app-combo-carousel',
    imports: [MoneyPipe, QuantityPipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    host: { class: 'block', '(window:resize)': 'measure()' },
    styles: `
        .display {
            font-family: 'Playfair Display', serif;
        }

        .script {
            font-family: 'Dancing Script', cursive;
        }

        ul {
            scrollbar-width: none;
        }
    `,
    template: `<section class="rounded-[24px] p-4 sm:p-6 bg-gradient-to-br from-[#e8281a] to-[#f6a623] shadow-[0_12px_34px_rgba(232,40,26,0.28)]" aria-labelledby="combosTitle">
        <div class="flex items-end justify-between gap-3 mb-4 text-white">
            <div>
                <span class="script text-2xl">Para aprovechar</span>
                <h2 id="combosTitle" class="display text-3xl! font-bold! m-0! text-white!">Nuestros Combos</h2>
            </div>
            @if (!atStart() || !atEnd()) {
                <div class="flex gap-2 shrink-0">
                    <button type="button" class="size-11 rounded-full bg-white text-[var(--brand)] border-0 cursor-pointer disabled:opacity-40 disabled:cursor-default" aria-label="Combos anteriores" [disabled]="atStart()" (click)="move(-1)"><i class="pi pi-chevron-left" aria-hidden="true"></i></button>
                    <button type="button" class="size-11 rounded-full bg-white text-[var(--brand)] border-0 cursor-pointer disabled:opacity-40 disabled:cursor-default" aria-label="Combos siguientes" [disabled]="atEnd()" (click)="move(1)"><i class="pi pi-chevron-right" aria-hidden="true"></i></button>
                </div>
            }
        </div>

        <ul #track class="flex gap-4 overflow-x-auto snap-x snap-mandatory motion-safe:scroll-smooth list-none p-0 m-0" (scroll)="measure()">
            @for (combo of combos(); track combo.id) {
                <li class="snap-start shrink-0 rounded-[18px] overflow-hidden bg-white dark:bg-[#221b18] flex flex-col" [class]="combos().length === 1 ? 'basis-full md:flex-row' : 'basis-[85%] md:basis-[calc(50%-0.5rem)]'">
                    <div class="flex h-44 bg-gradient-to-br from-[#fde7d9] to-[#fbd3a4] dark:from-[#2b211c] dark:to-[#1c1613]" [class]="combos().length === 1 ? 'md:h-72 md:w-1/2 md:shrink-0' : ''">
                        @for (image of images(combo); track image.url) {
                            <img [src]="image.url" [alt]="image.name" width="640" height="480" class="flex-1 min-w-0 h-full object-cover" />
                        } @empty {
                            <div class="w-full flex items-center justify-center text-[var(--accent)]" aria-hidden="true"><i class="pi pi-gift text-5xl"></i></div>
                        }
                    </div>
                    <div class="p-5 flex flex-col gap-2 grow min-w-0">
                        <h3 class="display text-xl! font-bold! m-0! text-[#1a1a1a]! dark:text-white! break-words">{{ combo.name }}</h3>
                        @if (combo.description) {
                            <p class="m-0 text-[13px] text-stone-500 dark:text-stone-400">{{ combo.description }}</p>
                        }
                        <ul class="list-none p-0 m-0 text-sm">
                            @for (item of combo.items; track $index) {
                                <li>{{ item.quantity | quantity }} × {{ item.name }}</li>
                            }
                        </ul>
                        <span class="self-start rounded-full bg-[var(--accent)]/20 text-[var(--brand)] dark:text-[var(--accent)] text-xs font-semibold px-3 py-1">Ahorrás {{ saving(combo) | money }}</span>
                        <div class="mt-auto pt-2 flex items-center justify-between gap-3">
                            <div class="flex flex-wrap items-baseline gap-x-2">
                                <span class="display text-2xl font-bold text-[var(--brand)]">{{ combo.finalPrice | money }}</span>
                                <s class="text-sm text-stone-500"><span class="sr-only">Precio de lista </span>{{ combo.listPrice | money }}</s>
                            </div>
                            @if (cart.quantityOf(-combo.id) === 0) {
                                <button type="button" class="size-11 shrink-0 rounded-full bg-[var(--brand)] hover:bg-[var(--brand-dark)] text-white cursor-pointer border-0" [attr.aria-label]="'Agregar ' + combo.name + ' al pedido'" (click)="add(combo)"><i class="pi pi-plus" aria-hidden="true"></i></button>
                            } @else {
                                <div class="inline-flex shrink-0 items-center gap-1 rounded-full bg-[var(--brand)] text-white">
                                    <button type="button" class="size-11 rounded-full bg-transparent border-0 text-white cursor-pointer" [attr.aria-label]="'Quitar uno de ' + combo.name" (click)="cart.setQuantity(-combo.id, cart.quantityOf(-combo.id) - 1)"><i class="pi pi-minus text-xs" aria-hidden="true"></i></button>
                                    <span class="min-w-5 text-center text-sm font-semibold" aria-live="polite">{{ cart.quantityOf(-combo.id) }}</span>
                                    <button type="button" class="size-11 rounded-full bg-transparent border-0 text-white cursor-pointer disabled:opacity-40" [attr.aria-label]="'Agregar uno de ' + combo.name" [disabled]="cart.quantityOf(-combo.id) >= max" (click)="add(combo)"><i class="pi pi-plus text-xs" aria-hidden="true"></i></button>
                                </div>
                            }
                        </div>
                    </div>
                </li>
            }
        </ul>
    </section>`
})
export class ComboCarousel {
    protected readonly cart = inject(CartStore);
    protected readonly max = MAX_QUANTITY;

    readonly combos = input.required<PublicCombo[]>();

    private readonly track = viewChild.required<ElementRef<HTMLUListElement>>('track');

    protected readonly atStart = signal(true);
    protected readonly atEnd = signal(true);

    constructor() {
        afterRenderEffect(() => {
            this.combos();
            this.measure();
        });
    }

    protected measure(): void {
        const { scrollLeft, clientWidth, scrollWidth } = this.track().nativeElement;

        // Con un margen de un píxel por el redondeo del zoom.
        this.atStart.set(scrollLeft <= 1);
        this.atEnd.set(scrollLeft + clientWidth >= scrollWidth - 1);
    }

    protected move(direction: 1 | -1): void {
        const element = this.track().nativeElement;
        const card = element.firstElementChild as HTMLElement | null;

        element.scrollBy({ left: direction * (card ? card.offsetWidth + 16 : element.clientWidth) });
    }

    /** La propia del combo o, si no tiene, las de sus productos, hasta tres. */
    protected images(combo: PublicCombo): { url: string; name: string }[] {
        if (combo.imageUrl) {
            return [{ url: combo.imageUrl, name: combo.name }];
        }

        return combo.items.flatMap((item) => (item.imageUrl ? [{ url: item.imageUrl, name: item.name }] : [])).slice(0, 3);
    }

    protected saving(combo: PublicCombo): number {
        return sumAmounts([combo.listPrice, -combo.finalPrice]);
    }

    protected add(combo: PublicCombo): void {
        this.cart.add({ id: -combo.id, name: combo.name, price: combo.finalPrice });
    }
}
