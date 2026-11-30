export default {
    'FX-04-01': async ({ api, expect }) => {
        const sessions = await api.list('/cash-sessions');

        expect('Sesiones de caja', sessions.length, 1);
        expect('Estado', sessions[0]?.status, 'OPEN');
        expect('Monto inicial', sessions[0]?.openingAmount, 10000);
    },

    'FX-04-02': async ({ api, expect }) => {
        const sessions = await api.list('/cash-sessions');
        const id = sessions[0]?.id;
        const entries = await api.list(`/cash-sessions/${id}/entries`);
        const summary = await api.get(`/cash-sessions/${id}/summary`);
        const amounts = (type) => entries.filter((entry) => entry.entryType === type).map((entry) => entry.amount);

        expect('Asientos', entries.length, 2);
        expect('Ingresos', amounts('CASH_IN').join(), '2000');
        expect('Egresos', amounts('CASH_OUT').join(), '-500');
        expect('Efectivo esperado', summary.cash.expectedAmount, 11500);
    },

    'FX-04-03': async ({ api, expect }) => {
        const sessions = await api.list('/cash-sessions');

        expect('Estado', sessions[0]?.status, 'CLOSED');
        expect('Efectivo esperado', sessions[0]?.expectedClosingAmount, 11500);
        expect('Efectivo contado', sessions[0]?.countedClosingAmount, 11400);
        expect('Diferencia', sessions[0]?.differenceAmount, -100);
    }
};
