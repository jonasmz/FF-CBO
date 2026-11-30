import { Routes } from '@angular/router';

export const appRoutes: Routes = [
    {
        path: '',
        loadComponent: () => import('./app/layout/component/app.layout').then((m) => m.AppLayout),
        children: [{ path: '', title: 'Inicio · Buena Onda', loadComponent: () => import('./app/features/home/home').then((m) => m.Home) }]
    },
    { path: 'auth', loadChildren: () => import('./app/features/identity/identity.routes').then((m) => m.identityRoutes) },
    { path: 'access-denied', title: 'Sin permiso · Buena Onda', loadComponent: () => import('./app/features/errors/access-denied').then((m) => m.AccessDenied) },
    { path: 'error', title: 'Error · Buena Onda', loadComponent: () => import('./app/features/errors/server-error').then((m) => m.ServerError) },
    { path: '**', title: 'Página no encontrada · Buena Onda', loadComponent: () => import('./app/features/errors/not-found').then((m) => m.NotFound) }
];
