import { Routes } from '@angular/router';

/** Pantallas de `/admin`, reservadas a ADMIN por la ruta que las carga. */
export const administrationRoutes: Routes = [
    { path: 'settings', title: 'Restaurante · Buena Onda', loadComponent: () => import('./settings/settings').then((m) => m.Settings) },
    { path: 'employees', title: 'Empleados · Buena Onda', loadComponent: () => import('./employees/employees').then((m) => m.Employees) },
    { path: 'print-agent', title: 'Agente de impresión · Buena Onda', loadComponent: () => import('./print-agent/print-agent-download').then((m) => m.PrintAgentDownload) },
    { path: 'menu-qr', title: 'Código QR del menú · Buena Onda', loadComponent: () => import('./menu-qr/menu-qr').then((m) => m.MenuQr) }
];
