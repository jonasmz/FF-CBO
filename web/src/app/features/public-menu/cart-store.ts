import { Injectable, computed, signal } from '@angular/core';

export interface CartLine {
    menuItemId: number;
    name: string;
    price: number;
    quantity: number;
}

const STORAGE_KEY = 'buenaonda.public-cart';

/** Máximo por producto: el pedido es una ayuda para recordar, no una compra. */
export const MAX_QUANTITY = 99;

/**
 * Pedido armado por el cliente para mostrarlo al mozo. Vive solo en el navegador (se conserva al recargar):
 * nunca se envía a la API.
 */
@Injectable({ providedIn: 'root' })
export class CartStore {
    private readonly state = signal<CartLine[]>(read());

    readonly lines = this.state.asReadonly();

    readonly count = computed(() => this.state().reduce((sum, line) => sum + line.quantity, 0));

    /** Redondeado por línea a centavos, como la caja. */
    readonly total = computed(() => this.state().reduce((sum, line) => sum + Math.round(line.price * line.quantity * 100) / 100, 0));

    quantityOf(menuItemId: number): number {
        return this.state().find((line) => line.menuItemId === menuItemId)?.quantity ?? 0;
    }

    add(item: { id: number; name: string; price: number }): void {
        this.setQuantity(item.id, this.quantityOf(item.id) + 1, item);
    }

    setQuantity(menuItemId: number, quantity: number, item?: { name: string; price: number }): void {
        const next = Math.min(Math.max(Math.trunc(quantity), 0), MAX_QUANTITY);
        const current = this.state();
        const existing = current.find((line) => line.menuItemId === menuItemId);

        if (next === 0) {
            this.save(current.filter((line) => line.menuItemId !== menuItemId));
        } else if (existing) {
            this.save(current.map((line) => (line.menuItemId === menuItemId ? { ...line, quantity: next } : line)));
        } else if (item) {
            this.save([...current, { menuItemId, name: item.name, price: item.price, quantity: next }]);
        }
    }

    clear(): void {
        this.save([]);
    }

    private save(lines: CartLine[]): void {
        this.state.set(lines);

        try {
            localStorage.setItem(STORAGE_KEY, JSON.stringify(lines));
        } catch {
            // Sin almacenamiento (modo privado): el pedido dura mientras la página siga abierta.
        }
    }
}

function read(): CartLine[] {
    try {
        const stored: unknown = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]');

        return Array.isArray(stored)
            ? stored.filter((line): line is CartLine => typeof line?.menuItemId === 'number' && typeof line.name === 'string' && typeof line.price === 'number' && Number.isInteger(line.quantity) && line.quantity > 0)
            : [];
    } catch {
        return [];
    }
}
