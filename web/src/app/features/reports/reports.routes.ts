import { Routes } from '@angular/router';
import { ReportFilterState } from './report-filter-state';

/** Secciones de `/reports`, reservadas a ADMIN por la ruta que las carga. Comparten el estado de los filtros. */
export const reportsRoutes: Routes = [
    {
        path: '',
        providers: [ReportFilterState],
        children: [
            { path: '', title: 'Reportes · Buena Onda', loadComponent: () => import('./reports-overview').then((m) => m.ReportsOverview) },
            { path: 'sales', title: 'Ventas · Buena Onda', loadComponent: () => import('./sales-section').then((m) => m.SalesSection) },
            { path: 'collections', title: 'Cobros y deudas · Buena Onda', loadComponent: () => import('./collections').then((m) => m.Collections) },
            { path: 'operations', title: 'Caja y compras · Buena Onda', loadComponent: () => import('./operations').then((m) => m.Operations) },
            { path: 'sales-payments', title: 'Ventas y cobros · Buena Onda', loadComponent: () => import('./sales-payments').then((m) => m.SalesPayments) }
        ]
    }
];
