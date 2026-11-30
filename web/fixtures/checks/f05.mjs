import { findBy } from '../lib/api.mjs';

export default {
    'FX-05-02': async ({ api, expect }) => {
        const tables = await api.list('/tables');
        const sales = await api.list('/sales');
        const sale = await api.get(`/sales/${findBy(sales, 'tableId', findBy(tables, 'tableNumber', 1).id).id}`);
        const quantity = (name) => sale.items.filter((item) => item.itemName === name).reduce((sum, item) => sum + item.quantity, 0);

        expect('Ventas', sales.length, 1);
        expect('Estado', sale.status, 'OPEN');
        expect('Hamburguesas', quantity('Hamburguesa'), 2);
        expect('Gaseosas', quantity('Gaseosa'), 2);
        expect('Total', sale.totalAmount, 13000);
    }
};
