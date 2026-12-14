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

        ul {
            scrollbar-width: none;
        }
    `,
    template: `<section class="w-fit max-w-full mx-auto rounded-[22px] p-3 bg-gradient-to-br from-[#e8281a] to-[#f6a623] shadow-[0_10px_28px_rgba(232,40,26,0.25)]" aria-labelledby="combosTitle">
        <div class="flex items-center justify-between gap-3 mb-3 px-1 text-white">
            <h2 id="combosTitle" class="display text-xl! font-bold! m-0! text-white!">Nuestros Combos</h2>
            @if (!atStart() || !atEnd()) {
                <div class="flex gap-2 shrink-0">
                    <button type="button" class="size-9 rounded-full bg-white text-[var(--brand)] border-0 cursor-pointer disabled:opacity-40 disabled:cursor-default" aria-label="Combos anteriores" [disabled]="atStart()" (click)="move(-1)"><i class="pi pi-chevron-left" aria-hidden="true"></i></button>
                    <button type="button" class="size-9 rounded-full bg-white text-[var(--brand)] border-0 cursor-pointer disabled:opacity-40 disabled:cursor-default" aria-label="Combos siguientes" [disabled]="atEnd()" (click)="move(1)"><i class="pi pi-chevron-right" aria-hidden="true"></i></button>
                </div>
            }
        </div>

        <ul #track class="flex gap-3 overflow-x-auto snap-x snap-mandatory motion-safe:scroll-smooth list-none p-0 m-0" (scroll)="measure()">
            @for (combo of combos(); track combo.id) {
                <!-- La imagen ocupa toda la tarjeta; los datos van sobre un degradado en su parte baja. -->
                <li class="relative snap-start shrink-0 w-[19rem] sm:w-[21rem] max-w-[78vw] h-72 rounded-[16px] overflow-hidden bg-[#2b211c] text-white">
                    <div class="absolute inset-0 flex">
                        @for (image of images(combo); track image.url) {
                            <img [src]="image.url" [alt]="image.name" width="640" height="480" class="flex-1 min-w-0 h-full object-cover" />
                        } @empty {
                            <div class="w-full flex items-center justify-center text-[var(--accent)]" aria-hidden="true"><i class="pi pi-gift text-6xl"></i></div>
                        }
                    </div>
                    <span class="absolute top-3 left-3 rounded-full bg-[var(--accent)] text-[#1a1a1a] text-xs font-semibold px-3 py-1 shadow">Ahorrás {{ saving(combo) | money }}</span>
                    <div class="absolute inset-x-0 bottom-0 p-3 pt-10 bg-gradient-to-t from-black/95 via-black/70 to-transparent">
                        <h3 class="display text-lg! font-bold! m-0! leading-tight! text-white! break-words">{{ combo.name }}</h3>
                        <p class="m-0 mt-1 text-xs text-stone-200 line-clamp-2">
                            @for (item of combo.items; track $index) {
                                {{ item.quantity | quantity }} × {{ item.name }}{{ $last ? '' : ' · ' }}
                            }
                        </p>
                        <div class="mt-2 flex items-center justify-between gap-3">
                            <div class="flex flex-wrap items-baseline gap-x-2">
                                <span class="display text-2xl font-bold">{{ combo.finalPrice | money }}</span>
                                <s class="text-sm text-stone-300"><span class="sr-only">Precio de lista </span>{{ combo.listPrice | money }}</s>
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

        element.scrollBy({ left: direction * (card ? card.offsetWidth + 12 : element.clientWidth) });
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
