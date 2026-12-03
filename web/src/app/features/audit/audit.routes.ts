import { Routes } from '@angular/router';
import { restoreFilters } from '@/app/shared/saved-filters/saved-filters';

/** Pantallas de `/audit`, reservadas a ADMIN por la ruta que las carga. */
export const auditRoutes: Routes = [
    { path: '', title: 'Auditoría · Buena Onda', canActivate: [restoreFilters('audit')], loadComponent: () => import('./list/audit-list').then((m) => m.AuditList) },
    { path: ':id', title: 'Evento de auditoría · Buena Onda', loadComponent: () => import('./detail/audit-detail').then((m) => m.AuditDetail) }
];
