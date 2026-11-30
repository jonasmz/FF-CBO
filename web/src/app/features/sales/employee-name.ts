import { Employee } from '@/app/features/administration/employees/employees-api';

export function fullName(employee: Employee): string {
    return `${employee.firstName} ${employee.lastName}`;
}

/** Nombre del empleado de una venta. La lista de CASHIER omite los inactivos (RU-05-14). */
export function employeeName(employees: Employee[], id: number): string {
    const employee = employees.find((candidate) => candidate.id === id);

    return employee ? fullName(employee) : `Empleado #${id}`;
}
