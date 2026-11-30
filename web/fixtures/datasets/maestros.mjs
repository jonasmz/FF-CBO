import { findBy } from '../lib/api.mjs';
import { daysFromToday } from '../lib/dates.mjs';

export const parent = 'identidad';

export async function load({ api }) {
    const settings = await api.get('/settings');
    await api.put('/settings', { ...settings, name: 'Buena Onda', currencyCode: 'ARS' });

    const employee = (employeeCode, firstName, lastName) => api.post('/employees', { employeeCode, firstName, lastName });
    const ana = await employee('E01', 'Ana', 'Pérez');
    await employee('E02', 'Bruno', 'Díaz');
    const carla = await employee('E03', 'Carla', 'Ruiz');
    await api.post(`/employees/${carla.id}/deactivate`);

    const cashier = findBy(await api.list('/users'), 'email', 'cajero@fixtures.local');
    await api.put(`/users/${cashier.id}/employee`, { employeeId: ana.id });

    const categories = {};
    for (const name of ['Comidas', 'Bebidas', 'Postres', 'Temporada']) {
        categories[name] = await api.post('/categories', { name });
    }

    const items = [
        ['HAM-01', 'Hamburguesa', 'Comidas', 5000],
        ['PAP-01', 'Papas fritas', 'Comidas', 3000],
        ['GAS-01', 'Gaseosa', 'Bebidas', 1500],
        ['POS-01', 'Flan', 'Postres', 2500],
        ['TEM-01', 'Pan dulce', 'Temporada', 4000]
    ];
    for (const [sku, name, category, price] of items) {
        const item = await api.post('/menu-items', { categoryId: categories[category].id, sku, name, price });

        if (sku === 'PAP-01') {
            await api.put(`/menu-items/${item.id}/availability`, { isAvailable: false });
        }
    }
    // Se desactiva después de cargar su producto, que así queda disponible pero no ofrecido.
    await api.put(`/categories/${categories.Temporada.id}`, { ...categories.Temporada, isActive: false });

    for (const [tableNumber, capacity] of [
        [1, 4],
        [2, 4],
        [3, 2],
        [4, 6],
        [9, 4]
    ]) {
        const table = await api.post('/tables', { tableNumber, capacity });

        if (tableNumber === 9) {
            await api.put(`/tables/${table.id}`, { ...table, isActive: false });
        }
    }

    const discount = (name, discountType, value, startDate, endDate) => api.post('/discounts', { name, discountType, value, startDate, endDate });
    await discount('Promo 10 %', 'PERCENTAGE', 10);
    await discount('Fijo 500', 'FIXED_AMOUNT', 500);
    await discount('Vencido 20 %', 'PERCENTAGE', 20, daysFromToday(-30), daysFromToday(-1));
}
