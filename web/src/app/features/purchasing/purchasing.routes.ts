import { Routes } from '@angular/router';

/** Pantallas de `/purchasing`, reservadas a ADMIN por la ruta que las carga. */
export const purchasingRoutes: Routes = [
    { path: '', pathMatch: 'full', redirectTo: 'suppliers' },
    { path: 'suppliers', title: 'Proveedores · Buena Onda', loadComponent: () => import('./suppliers/suppliers').then((m) => m.Suppliers) }
];
