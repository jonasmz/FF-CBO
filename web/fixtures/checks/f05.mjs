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
    },

    'FX-05-03': async ({ api, expect }) => {
        const tables = await api.list('/tables');
        const sales = await api.list('/sales');
        const methods = await api.list('/payment-methods');
        const sale = await api.get(`/sales/${findBy(sales, 'tableId', findBy(tables, 'tableNumber', 1).id).id}`);
        const sessions = await api.list('/cash-sessions');
        const summary = await api.get(`/cash-sessions/${sessions[0]?.id}/summary`);
        const paid = (code) => sale.payments.filter((payment) => payment.paymentMethodId === findBy(methods, 'code', code).id).reduce((sum, payment) => sum + payment.amount, 0);

        expect('Descuentos', sale.discounts.map((discount) => discount.name).join(), 'Promo 10 %');
        expect('Total', sale.totalAmount, 11700);
        expect('Saldo', sale.balanceAmount, 0);
        expect('Cobros', sale.payments.length, 2);
        expect('Efectivo', paid('CASH'), 5000);
        expect('Débito', paid('DEBIT_CARD'), 6700);
        expect('Efectivo esperado', summary.cash.expectedAmount, 15000);
    },

    'FX-05-04': async ({ api, expect }) => {
        const tables = await api.list('/tables');
        const sales = await api.list('/sales');
        const ingredients = await api.list('/ingredients');
        const stock = (name) => findBy(ingredients, 'name', name).stockQuantity;
        const statuses = (number) =>
            sales
                .filter((sale) => sale.tableId === findBy(tables, 'tableNumber', number).id)
                .map((sale) => sale.status)
                .join();

        expect('Ventas', sales.length, 2);
        expect('Mesa 1', statuses(1), 'COMPLETED');
        expect('Mesa 2', statuses(2), 'CANCELLED');
        expect('Stock Pan', stock('Pan'), 68);
        expect('Stock Carne', stock('Carne'), 4700);
        expect('Stock Queso', stock('Queso'), 940);
        expect('Stock Gaseosa lata', stock('Gaseosa lata'), 22);
    }
};
