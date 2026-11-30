import { findBy } from '../lib/api.mjs';

export default {
    'FX-03-02': async ({ api, expect }) => {
        const items = await api.list('/menu-items');

        expect('Precio del Flan', findBy(items, 'sku', 'POS-01').price, 2800);
        expect('Papas fritas disponible', findBy(items, 'sku', 'PAP-01').isAvailable, true);
    }
};
