import { balanceAfter, changeDue } from './money';

describe('dinero', () => {
    it('calcula el vuelto sin errores de coma flotante', () => {
        expect(changeDue(6000, 5000)).toBe(1000);
        expect(changeDue(0.3, 0.1)).toBe(0.2);
        expect(changeDue(0.3, 0.1 + 0.2)).toBe(0);
        expect(changeDue(4999.99, 5000)).toBeNull();
    });

    it('calcula el saldo que queda', () => {
        expect(balanceAfter(11700, 5000)).toBe(6700);
        expect(balanceAfter(100.3, 100.1)).toBe(0.2);
        expect(balanceAfter(6700, 6700.01)).toBeNull();
    });
});
