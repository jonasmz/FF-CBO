export const parent = 'inventario';

export async function load({ cashier }) {
    const api = await cashier();
    await api.post('/cash-sessions', { openingAmount: 10000 });
}
