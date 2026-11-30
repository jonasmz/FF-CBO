import { Routes } from '@angular/router';

/** Pantallas de `/audit`, reservadas a ADMIN por la ruta que las carga. */
export const auditRoutes: Routes = [
    { path: '', title: 'Auditoría · Buena Onda', loadComponent: () => import('./list/audit-list').then((m) => m.AuditList) },
    { path: ':id', title: 'Evento de auditoría · Buena Onda', loadComponent: () => import('./detail/audit-detail').then((m) => m.AuditDetail) }
];
