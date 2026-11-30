import { findSales } from '../lib/sales.mjs';

export default {
    'FX-06-01': async ({ api, expect }) => {
        const { v1, v2, v3 } = await findSales(api);
        const count = async (path) => (await api.list(path)).length;

        expect('Ajustes de V3', await count(`/adjustments?saleId=${v3.id}`), 1);
        expect('Ajustes de V1', await count(`/adjustments?saleId=${v1.id}`), 0);
        expect('Reintegros de V2', await count(`/refunds?saleId=${v2.id}`), 1);
        expect('Reintegros pendientes', await count('/refunds?status=PENDING'), 1);
        expect('Reintegros confirmados', await count('/refunds?status=CONFIRMED'), 0);
    }
};
