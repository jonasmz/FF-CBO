import { findBy } from '../lib/api.mjs';
import { daysFromToday } from '../lib/dates.mjs';

export const parent = 'maestros';

export async function load({ api }) {
    const ingredients = {};
    for (const [name, baseUnit, unitPrice, stock] of [
        ['Pan', 'un', 200, 50],
        ['Carne', 'g', 8, 5000],
        ['Queso', 'g', 10, 1000],
        ['Gaseosa lata', 'un', 600, 24]
    ]) {
        ingredients[name] = await api.post('/ingredients', { name, baseUnit, unitPrice });
        await api.post(`/ingredients/${ingredients[name].id}/adjustments`, { quantityDelta: stock, reason: 'Carga inicial' });
    }

    const menuItems = await api.list('/menu-items');
    const recipe = (sku, consumption) =>
        api.put(`/menu-items/${findBy(menuItems, 'sku', sku).id}/recipe`, {
            items: consumption.map(([name, quantityRequired]) => ({ ingredientId: ingredients[name].id, quantityRequired }))
        });
    await recipe('HAM-01', [
        ['Pan', 1],
        ['Carne', 150],
        ['Queso', 30]
    ]);
    await recipe('GAS-01', [['Gaseosa lata', 1]]);

    const supplier = await api.post('/suppliers', { name: 'Distribuidora Sur' });
    const order = (orderNumber, name, quantity, unitPrice) =>
        api.post('/purchase-orders', {
            supplierId: supplier.id,
            orderNumber,
            orderDate: daysFromToday(0),
            items: [{ ingredientId: ingredients[name].id, quantity, unitPrice }]
        });

    const received = await order('OC-0001', 'Pan', 20, 220);
    await api.post(`/purchase-orders/${received.id}/order`);
    await api.post(`/purchase-orders/${received.id}/receive`);

    const ordered = await order('OC-0002', 'Carne', 2000, 8.5);
    await api.post(`/purchase-orders/${ordered.id}/order`);

    await order('OC-0003', 'Queso', 500, 11);
}
