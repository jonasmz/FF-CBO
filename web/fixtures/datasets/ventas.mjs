import { findBy } from '../lib/api.mjs';

export const parent = 'jornada';

export async function load({ cashier }) {
    const api = await cashier();
    const menuItems = await api.list('/menu-items');
    const tables = await api.list('/tables');
    const discounts = await api.list('/discounts');
    const paymentMethods = await api.list('/payment-methods');

    const sell = async ({ table, lines, discount, payments = [], complete = false }) => {
        const sale = await api.post('/sales', {
            saleType: table ? 'TABLE' : 'DIRECT',
            tableId: table ? findBy(tables, 'tableNumber', table).id : null
        });

        for (const [sku, quantity] of lines) {
            await api.post(`/sales/${sale.id}/items`, { menuItemId: findBy(menuItems, 'sku', sku).id, quantity });
        }
        if (discount) {
            await api.post(`/sales/${sale.id}/discounts`, { discountId: findBy(discounts, 'name', discount).id });
        }
        for (const [code, amount] of payments) {
            await api.post(`/sales/${sale.id}/payments`, { paymentMethodId: findBy(paymentMethods, 'code', code).id, amount });
        }
        if (complete) {
            await api.post(`/sales/${sale.id}/complete`);
        }
    };

    // V1
    await sell({
        table: 1,
        lines: [
            ['HAM-01', 2],
            ['GAS-01', 2]
        ],
        discount: 'Promo 10 %',
        payments: [
            ['CASH', 5000],
            ['DEBIT_CARD', 6700]
        ],
        complete: true
    });
    // V2
    await sell({
        lines: [
            ['HAM-01', 1],
            ['POS-01', 1]
        ],
        payments: [['CASH', 7500]],
        complete: true
    });
    // V3
    await sell({
        table: 2,
        lines: [
            ['GAS-01', 2],
            ['POS-01', 1]
        ]
    });

    const session = await api.get('/cash-sessions/current');
    const movement = (entryType, amount, description) => api.post(`/cash-sessions/${session.id}/movements`, { entryType, amount, description });
    await movement('CASH_IN', 2000, 'Cambio');
    await movement('CASH_OUT', 500, 'Hielo');
}
