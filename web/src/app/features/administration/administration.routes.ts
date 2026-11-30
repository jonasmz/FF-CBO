import { Routes } from '@angular/router';

/** Pantallas de `/admin`, reservadas a ADMIN por la ruta que las carga. */
export const administrationRoutes: Routes = [
    { path: 'settings', title: 'Restaurante · Buena Onda', loadComponent: () => import('./settings/settings').then((m) => m.Settings) },
    { path: 'employees', title: 'Empleados · Buena Onda', loadComponent: () => import('./employees/employees').then((m) => m.Employees) }
];
