import { findBy } from '../lib/api.mjs';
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
    },

    'FX-06-02': async ({ api, expect }) => {
        const { v3 } = await findSales(api);
        const adjustments = await api.list(`/adjustments?saleId=${v3.id}`);
        const withStatus = (status) => adjustments.filter((adjustment) => adjustment.status === status).map((adjustment) => `${adjustment.adjustmentType} ${adjustment.amount}`);

        expect('Ajustes de V3', adjustments.length, 2);
        expect('Pendientes', withStatus('PENDING').join(), 'PRODUCT_VOID 1500');
        expect(
            'Cancelados',
            withStatus('CANCELLED')
                .map((text) => text.split(' ')[0])
                .join(),
            'COURTESY'
        );
    },

    'FX-06-03': async ({ api, expect }) => {
        const { v3 } = await findSales(api);
        const ingredients = await api.list('/ingredients');
        const sessions = await api.list('/cash-sessions');
        const entries = await api.list(`/cash-sessions/${sessions[0]?.id}/entries`);
        const [adjustment] = await api.list(`/adjustments?saleId=${v3.id}`);
        const amounts = (matches) =>
            entries
                .filter(matches)
                .map((entry) => entry.amount)
                .join();

        expect('Estado de V3', v3.status, 'COMPLETED');
        expect('Stock Gaseosa lata', findBy(ingredients, 'name', 'Gaseosa lata').stockQuantity, 21);
        expect(
            'Asiento de venta',
            amounts((entry) => entry.saleId === v3.id),
            '5500'
        );
        expect(
            'Asiento de anulación',
            amounts((entry) => entry.saleAdjustmentId === adjustment?.id),
            '-1500'
        );
    },

    'FX-06-04': async ({ api, expect }) => {
        const { v2 } = await findSales(api);
        const [session] = await api.list('/cash-sessions');
        const summary = await api.get(`/cash-sessions/${session?.id}/summary`);
        const refunds = await api.list(`/refunds?saleId=${v2.id}`);

        expect('Estado de la caja', session?.status, 'CLOSED');
        expect('Efectivo contado', session?.countedClosingAmount, 25500);
        expect('Diferencia', session?.differenceAmount, 0);
        expect('Resultado de ventas', summary.salesResult.netAmount, 20700);
        expect('Reintegro de V2', refunds.map((refund) => refund.status).join(), 'CONFIRMED');
    }
};
