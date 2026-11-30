import { findBy } from '../lib/api.mjs';

export default {
    'FX-07-01': async ({ api, expect }) => {
        const ingredients = await api.list('/ingredients');
        const stock = (name) => findBy(ingredients, 'name', name).stockQuantity;

        expect('Stock de Pan', stock('Pan'), 68);
        expect('Stock de Queso', stock('Queso'), 1100);
        expect('Unidad del Pan', findBy(ingredients, 'name', 'Pan').baseUnit, 'un');
    },

    'FX-07-02': async ({ api, expect }) => {
        const ingredients = await api.list('/ingredients');
        const menuItems = await api.list('/menu-items');
        const recipe = async (sku) => {
            const { items } = await api.get(`/menu-items/${findBy(menuItems, 'sku', sku).id}/recipe`);

            return items.map((item) => `${findBy(ingredients, 'id', item.ingredientId).name} ${item.quantityRequired}`).join(', ') || 'sin receta';
        };

        expect('Receta del Flan', await recipe('POS-01'), 'Queso 20');
        expect('Receta de la Gaseosa', await recipe('GAS-01'), 'sin receta');
    },

    'FX-07-04': async ({ api, expect }) => {
        const ingredients = await api.list('/ingredients');
        const meat = findBy(ingredients, 'name', 'Carne');
        const orders = await api.list('/purchase-orders');
        const received = findBy(orders, 'orderNumber', 'OC-0002');
        const ordered = findBy(orders, 'orderNumber', 'OC-0003');
        const { items } = await api.get(`/purchase-orders/${ordered.id}`);
        const lines = items.map((item) => `${findBy(ingredients, 'id', item.ingredientId).name} ${item.quantity} × ${item.unitPrice}`).join(', ');

        expect('Stock de Carne', meat.stockQuantity, 7000);
        expect('Costo de Carne', meat.unitPrice, 8.5);
        expect('Estado de OC-0002', received.status, 'RECEIVED');
        expect('Estado de OC-0003', ordered.status, 'ORDERED');
        expect('Líneas de OC-0003', lines, 'Queso 500 × 11, Pan 10 × 230');
        expect('Total de OC-0003', ordered.totalAmount, 7800);
    }
};
