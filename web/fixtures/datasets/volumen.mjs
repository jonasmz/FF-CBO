export const parent = 'maestros';

export async function load({ api }) {
    for (let number = 1; number <= 25; number++) {
        const code = `V${String(number).padStart(2, '0')}`;
        await api.post('/employees', { employeeCode: code, firstName: 'Empleado', lastName: code });
    }
}
