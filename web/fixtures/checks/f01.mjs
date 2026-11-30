import { findBy } from '../lib/api.mjs';

export default {
    'FX-01-04': async ({ api, expect }) => {
        const user = findBy(await api.list('/users'), 'email', 'nuevo@fixtures.local');
        expect('Rol de nuevo@', user.role, 'CASHIER');
        expect('nuevo@ activo', user.isActive, true);
        expect('nuevo@ con contraseña', user.hasPassword, true);
    }
};
