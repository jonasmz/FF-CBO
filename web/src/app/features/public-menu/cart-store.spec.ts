import { TestBed } from '@angular/core/testing';
import { CartStore, MAX_QUANTITY } from './cart-store';

describe('CartStore', () => {
    beforeEach(() => localStorage.clear());

    it('suma el pedido, lo conserva al recargar y nunca baja de cero ni pasa el máximo', () => {
        const cart = TestBed.inject(CartStore);

        cart.add({ id: 1, name: 'Hamburguesa', price: 10.5 });
        cart.add({ id: 1, name: 'Hamburguesa', price: 10.5 });
        cart.add({ id: 2, name: 'Agua', price: 3 });

        expect(cart.count()).toBe(3);
        expect(cart.total()).toBe(24);
        expect(JSON.parse(localStorage.getItem('buenaonda.public-cart') ?? '[]')).toHaveLength(2);

        cart.setQuantity(1, 1000);
        expect(cart.quantityOf(1)).toBe(MAX_QUANTITY);

        cart.setQuantity(2, -5);
        expect(cart.quantityOf(2)).toBe(0);
        expect(cart.lines()).toHaveLength(1);
    });
});
