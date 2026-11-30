import { findBy } from './api.mjs';

/** Las ventas del dataset `ventas`, con su detalle. Se reconocen por el tipo y la mesa. */
export async function findSales(api) {
    const tables = await api.list('/tables');
    const sales = await api.list('/sales');
    const detail = (key, value) => api.get(`/sales/${findBy(sales, key, value).id}`);
    const tableId = (number) => findBy(tables, 'tableNumber', number).id;

    return {
        v1: await detail('tableId', tableId(1)),
        v2: await detail('saleType', 'DIRECT'),
        v3: await detail('tableId', tableId(2))
    };
}
