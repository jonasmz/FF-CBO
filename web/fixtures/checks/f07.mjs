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
    }
};
