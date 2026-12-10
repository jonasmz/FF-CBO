import { findBy } from '../lib/api.mjs';
import { daysFromToday } from '../lib/dates.mjs';

/** Ventas de hoy con sus cobros, del informe de ventas y cobros. */
async function salesWithPayments(api) {
    const today = daysFromToday(0);
    const page = await api.get(`/reports/sales-payments?from=${today}&to=${today}&page=1&pageSize=100`);

    return page.items;
}

export default {
    'FX-13-01': async ({ api, expect }) => {
        const sales = await salesWithPayments(api);
        const debt = sales.filter((sale) => sale.hasDebt);

        expect('Ventas cargadas', sales.length, 5);
        expect('Ventas con deuda', debt.length, 2);
        expect('Deuda total', debt.reduce((sum, sale) => sum + sale.balanceAmount, 0), 5500);
        expect('Ventas sin cobros', sales.filter((sale) => sale.payments.length === 0).length, 1);
        expect('Cobros de la venta con cobro posterior', findBy(sales, 'totalAmount', 10000).payments.length, 2);

        const sessions = await api.list('/cash-sessions');
        const closed = sessions.filter((session) => session.closedAt !== null);

        expect('Sesiones cerradas', closed.length, 1);
        expect('Diferencia de caja', closed[0].differenceAmount, -500);
    }
};
