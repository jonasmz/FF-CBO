import { balanceAfter, changeDue, maxRefundUnit, purchaseLineTotal, purchaseOrderTotal, sumAmounts, unassignedAmount, comboPrice } from './money';

describe('dinero', () => {
    it('suma importes sin errores de coma flotante', () => {
        expect(sumAmounts([0.1, 0.2])).toBe(0.3);
        expect(sumAmounts([])).toBe(0);
    });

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

    it('calcula el importe unitario máximo a reintegrar', () => {
        expect(maxRefundUnit(5000, 11700, 13000)).toBe(4500);
        expect(maxRefundUnit(2500, 7500, 7500)).toBe(2500);
        expect(maxRefundUnit(10, 200, 300)).toBe(6.67);
        expect(maxRefundUnit(0.01, 1, 2)).toBe(0.01);
        expect(maxRefundUnit(9999999999.99, 999999999999.99, 999999999999.99)).toBe(9999999999.99);
    });

    it('calcula lo que falta repartir entre las devoluciones', () => {
        expect(unassignedAmount(2500, [2500, null])).toBe(0);
        expect(unassignedAmount(0.3, [0.1, 0.2])).toBe(0);
        expect(unassignedAmount(2500, [2000])).toBe(500);
        expect(unassignedAmount(2500, [2000, 600])).toBe(-100);
    });

    it('calcula la vista previa de los totales de una orden de compra', () => {
        expect(purchaseLineTotal(2000, 8.5)).toBe(17000);
        expect(purchaseLineTotal(1.005, 1)).toBe(1.01);
        expect(purchaseLineTotal(0.0001, 49.9999)).toBe(0);
        expect(purchaseLineTotal(null, 230)).toBeNull();
        expect(
            purchaseOrderTotal([
                { quantity: 500, unitPrice: 11 },
                { quantity: 10, unitPrice: 230 }
            ])
        ).toBe(7800);
        // Cada línea se redondea antes de sumar.
        expect(
            purchaseOrderTotal([
                { quantity: 1, unitPrice: 0.005 },
                { quantity: 1, unitPrice: 0.005 },
                { quantity: 3, unitPrice: null }
            ])
        ).toBe(0.02);
    });
});

describe('comboPrice', () => {
    const lines = [
        { unitPrice: 33.33, quantity: 1.5 },
        { unitPrice: 10, quantity: 2 }
    ];

    it('redondea cada línea y el porcentaje como la API', () => {
        expect(comboPrice(lines, 'PERCENTAGE', 10)).toEqual({ listPrice: 70, discountAmount: 7, finalPrice: 63 });
        expect(comboPrice(lines, 'FIXED_AMOUNT', 5.5)).toEqual({ listPrice: 70, discountAmount: 5.5, finalPrice: 64.5 });
    });

    it('espera todos los datos', () => {
        expect(comboPrice([{ unitPrice: null, quantity: 1 }], 'PERCENTAGE', 10)).toBeNull();
        expect(comboPrice(lines, 'PERCENTAGE', null)).toEqual({ listPrice: 70, discountAmount: null, finalPrice: null });
    });
});
