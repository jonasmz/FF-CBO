export const parent = 'base';

export async function load({ api, anonymous, mail, config }) {
    const createCashier = async (email) => {
        await mail.clear(email);
        const user = await api.post('/users', { email, role: 'CASHIER' });
        // Igual que en producción: la contraseña se define con el enlace que llega por correo.
        await anonymous.post('/auth/reset-password', {
            email,
            token: await mail.resetToken(email),
            newPassword: config.userPassword
        });
        return user;
    };

    await createCashier('cajero@fixtures.local');
    const inactive = await createCashier('baja@fixtures.local');
    await api.post(`/users/${inactive.id}/deactivate`);
}
