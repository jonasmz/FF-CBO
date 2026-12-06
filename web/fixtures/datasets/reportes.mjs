import { findBy } from '../lib/api.mjs';
import { findSales } from '../lib/sales.mjs';

export const parent = 'reversas';

/**
 * Escenario de reportes sobre `reversas`. Confirma la anulación y el reintegro, agrega ventas con cobro parcial y
 * posterior y sin cobros, y cierra la caja con un faltante. La antigüedad de la deuda no se puede retrasar por la API:
 * toda la deuda queda en el tramo de 0 a 7 días.
 */
export async function load({ api: admin, cashier }) {
    const api = await cashier();
    const menuItems = await api.list('/menu-items');
    const tables = await api.list('/tables');
    const paymentMethods = await api.list('/payment-methods');
    const method = (code) => findBy(paymentMethods, 'code', code).id;
    const { v3 } = await findSales(api);

    // Reversas: anulación de 1 Gaseosa en V3 (queda en 4000) y reintegro de 2500 en efectivo sobre V2.
    for (const adjustment of await admin.list('/adjustments?status=PENDING')) {
        await admin.post(`/adjustments/${adjustment.id}/confirm`);
    }
    for (const refund of await admin.list('/refunds?status=PENDING')) {
        await admin.post(`/refunds/${refund.id}/confirm`, { payments: [{ paymentMethodId: method('CASH'), amount: 2500 }] });
    }

    // V3 se cobra completa con tarjeta y se completa.
    await api.post(`/sales/${v3.id}/payments`, { paymentMethodId: method('DEBIT_CARD'), amount: 4000 });
    await api.post(`/sales/${v3.id}/complete`);

    const open = async (table) =>
        api.post('/sales', { saleType: table ? 'TABLE' : 'DIRECT', tableId: table ? findBy(tables, 'tableNumber', table).id : null });
    const add = (sale, sku, quantity) => api.post(`/sales/${sale.id}/items`, { menuItemId: findBy(menuItems, 'sku', sku).id, quantity });

    // V4: 10000, cobro parcial en efectivo (4000), completada con saldo 6000 y un cobro posterior de 2000 con tarjeta. Debe 4000.
    const v4 = await open(3);
    await add(v4, 'HAM-01', 2);
    await api.post(`/sales/${v4.id}/payments`, { paymentMethodId: method('CASH'), amount: 4000 });
    await api.post(`/sales/${v4.id}/complete`);
    await api.post(`/sales/${v4.id}/payments`, { paymentMethodId: method('DEBIT_CARD'), amount: 2000 });

    // V5: 1500, completada sin cobros. Debe 1500 y su lista de cobros queda vacía.
    const v5 = await open(null);
    await add(v5, 'GAS-01', 1);
    await api.post(`/sales/${v5.id}/complete`);

    // Efectivo esperado: 10000 + 5000 + 7500 + 4000 + 2000 − 500 − 2500 = 25500. Se cuentan 25000: faltante de 500.
    const session = await api.get('/cash-sessions/current');
    await api.post(`/cash-sessions/${session.id}/close`, { countedAmount: 25000 });
}
