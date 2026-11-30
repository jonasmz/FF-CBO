import { findBy } from '../lib/api.mjs';

export default {
    'FX-02-03': async ({ api, expect }) => {
        const users = await api.list('/users');
        const employees = await api.list('/employees');
        const codeOf = (user) => employees.find((employee) => employee.id === user.employeeId)?.employeeCode ?? null;

        expect('Empleado del administrador', codeOf(findBy(users, 'role', 'ADMIN')), 'E02');
        expect('Empleado de cajero@', codeOf(findBy(users, 'email', 'cajero@fixtures.local')), 'E01');
    }
};
