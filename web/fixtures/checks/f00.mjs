import { findBy } from '../lib/api.mjs';
import { findSales } from '../lib/sales.mjs';

export default {
    'FX-00-04': async ({ api, expect }) => {
        const session = await api.get('/cash-sessions/current');
        const summary = await api.get(`/cash-sessions/${session.id}/summary`);
        expect('Efectivo esperado', summary.cash.expectedAmount, 24000);

        const ingredients = await api.list('/ingredients');
        for (const [name, stock] of [
            ['Pan', 67],
            ['Carne', 4550],
            ['Queso', 910],
            ['Gaseosa lata', 22]
        ]) {
            expect(`Stock de ${name}`, findBy(ingredients, 'name', name).stockQuantity, stock);
        }

        const { v1, v2, v3 } = await findSales(api);
        expect('Estado de V1', v1.status, 'COMPLETED');
        expect('Estado de V2', v2.status, 'COMPLETED');
        expect('Estado de V3', v3.status, 'OPEN');
        expect('Saldo de V3', v3.balanceAmount, 5500);

        const voids = await api.list('/adjustments?status=PENDING');
        expect('Ajustes pendientes', voids.length, 1);
        expect('Tipo del ajuste', voids[0]?.adjustmentType, 'PRODUCT_VOID');
        expect('Importe de la anulación', voids[0]?.amount, 1500);

        // El filtro por estado de los reintegros todavía no existe en la API (API-02).
        const refunds = (await api.list('/refunds')).filter((refund) => refund.status === 'PENDING');
        expect('Reintegros pendientes', refunds.length, 1);
        expect('Importe del reintegro', refunds[0]?.totalAmount, 2500);
    }
};
