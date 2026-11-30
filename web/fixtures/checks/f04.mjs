export default {
    'FX-04-01': async ({ api, expect }) => {
        const sessions = await api.list('/cash-sessions');

        expect('Sesiones de caja', sessions.length, 1);
        expect('Estado', sessions[0]?.status, 'OPEN');
        expect('Monto inicial', sessions[0]?.openingAmount, 10000);
    }
};
