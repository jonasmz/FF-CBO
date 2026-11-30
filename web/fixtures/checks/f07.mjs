import { findBy } from '../lib/api.mjs';

export default {
    'FX-07-01': async ({ api, expect }) => {
        const ingredients = await api.list('/ingredients');
        const stock = (name) => findBy(ingredients, 'name', name).stockQuantity;

        expect('Stock de Pan', stock('Pan'), 68);
        expect('Stock de Queso', stock('Queso'), 1100);
        expect('Unidad del Pan', findBy(ingredients, 'name', 'Pan').baseUnit, 'un');
    }
};
