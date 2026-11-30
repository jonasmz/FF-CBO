import { findBy } from '../lib/api.mjs';
import { findSales } from '../lib/sales.mjs';

export const parent = 'ventas';

export async function load({ cashier }) {
    const api = await cashier();
    const { v2, v3 } = await findSales(api);

    await api.post(`/sales/${v3.id}/adjustments`, {
        adjustmentType: 'PRODUCT_VOID',
        saleItemId: findBy(v3.items, 'itemName', 'Gaseosa').id,
        quantity: 1,
        restock: true,
        reason: 'Pedido por error'
    });

    await api.post(`/sales/${v2.id}/refunds`, {
        reason: 'Producto en mal estado',
        items: [{ saleItemId: findBy(v2.items, 'itemName', 'Flan').id, quantity: 1, unitAmount: 2500, restock: false }]
    });
}
