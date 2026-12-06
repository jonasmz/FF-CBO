import { Routes } from '@angular/router';
import { authenticatedGuard, roleGuard } from '@/app/core/auth/guards';

export const appRoutes: Routes = [
    {
        path: '',
        loadComponent: () => import('./app/layout/component/app.layout').then((m) => m.AppLayout),
        canActivate: [authenticatedGuard],
        children: [
            { path: '', title: 'Inicio · Buena Onda', loadComponent: () => import('./app/features/home/home').then((m) => m.Home) },
            { path: 'account/password', title: 'Mi contraseña · Buena Onda', loadComponent: () => import('./app/features/identity/change-password/change-password').then((m) => m.ChangePassword) },
            { path: 'floor', title: 'Salón · Buena Onda', loadComponent: () => import('./app/features/sales/floor/floor').then((m) => m.Floor) },
            { path: 'sales', loadChildren: () => import('./app/features/sales/sales.routes').then((m) => m.salesRoutes) },
            { path: 'reversals', loadChildren: () => import('./app/features/reversals/reversals.routes').then((m) => m.reversalsRoutes) },
            { path: 'printer', title: 'Impresora · Buena Onda', loadComponent: () => import('./app/features/printing/printer-page').then((m) => m.PrinterPage) },
            { path: 'cash', loadChildren: () => import('./app/features/cash/cash.routes').then((m) => m.cashRoutes) },
            { path: 'catalog', canActivate: [roleGuard('ADMIN')], loadChildren: () => import('./app/features/catalog/catalog.routes').then((m) => m.catalogRoutes) },
            { path: 'inventory', canActivate: [roleGuard('ADMIN')], loadChildren: () => import('./app/features/inventory/inventory.routes').then((m) => m.inventoryRoutes) },
            { path: 'purchasing', canActivate: [roleGuard('ADMIN')], loadChildren: () => import('./app/features/purchasing/purchasing.routes').then((m) => m.purchasingRoutes) },
            { path: 'reports', canActivate: [roleGuard('ADMIN')], loadChildren: () => import('./app/features/reports/reports.routes').then((m) => m.reportsRoutes) },
            { path: 'reports/sales', title: 'Reportes de ventas · Buena Onda', canActivate: [roleGuard('ADMIN')], loadComponent: () => import('./app/features/reports/sales-report').then((m) => m.SalesReportPage) },
            { path: 'audit', canActivate: [roleGuard('ADMIN')], loadChildren: () => import('./app/features/audit/audit.routes').then((m) => m.auditRoutes) },
            { path: 'admin/users', title: 'Usuarios · Buena Onda', canActivate: [roleGuard('ADMIN')], loadComponent: () => import('./app/features/identity/users/users').then((m) => m.Users) },
            { path: 'admin', canActivate: [roleGuard('ADMIN')], loadChildren: () => import('./app/features/administration/administration.routes').then((m) => m.administrationRoutes) }
        ]
    },
    { path: 'menu', title: 'Carta · Buena Onda', loadComponent: () => import('./app/features/public-menu/public-menu').then((m) => m.PublicMenu) },
    { path: 'auth', loadChildren: () => import('./app/features/identity/identity.routes').then((m) => m.identityRoutes) },
    { path: 'access-denied', title: 'Sin permiso · Buena Onda', loadComponent: () => import('./app/features/errors/access-denied').then((m) => m.AccessDenied) },
    { path: 'error', title: 'Error · Buena Onda', loadComponent: () => import('./app/features/errors/server-error').then((m) => m.ServerError) },
    { path: '**', title: 'Página no encontrada · Buena Onda', loadComponent: () => import('./app/features/errors/not-found').then((m) => m.NotFound) }
];
