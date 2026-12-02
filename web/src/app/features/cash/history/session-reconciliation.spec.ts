import { describe, expect, it } from 'vitest';
import { reconcileSession } from './session-reconciliation';

const method = (netAmount: number) => ({ paymentMethodId: 1, code: 'X', name: 'X', affectsCashBalance: true, paymentsAmount: netAmount, refundsAmount: 0, netAmount });
const result = (netAmount: number) => ({ salesAmount: netAmount, productVoidsAmount: 0, courtesiesAmount: 0, refundsAmount: 0, netAmount });

describe('reconcileSession', () => {
    it('no deja diferencia cuando todo lo vendido se cobró en la sesión', () => {
        expect(reconcileSession({ paymentMethods: [method(12500), method(6700)], salesResult: result(19200) })).toEqual({ collected: 19200, difference: 0 });
    });

    it('suma sin errores de coma flotante', () => {
        expect(reconcileSession({ paymentMethods: [method(0.1), method(0.2)], salesResult: result(0.3) }).difference).toBe(0);
    });

    it('la diferencia es positiva si quedó algo sin cobrar y negativa si se cobró de más', () => {
        expect(reconcileSession({ paymentMethods: [method(8000)], salesResult: result(9000) }).difference).toBe(1000);
        expect(reconcileSession({ paymentMethods: [method(9000)], salesResult: result(8000) }).difference).toBe(-1000);
    });

    it('sin cobros, la diferencia es todo el resultado', () => {
        expect(reconcileSession({ paymentMethods: [], salesResult: result(4500) })).toEqual({ collected: 0, difference: 4500 });
    });
});
