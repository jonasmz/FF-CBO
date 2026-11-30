import { Routes } from '@angular/router';

/** Pantallas de `/sales`. */
export const salesRoutes: Routes = [
    { path: '', title: 'Ventas · Buena Onda', loadComponent: () => import('./list/sales-list').then((m) => m.SalesList) },
    { path: ':id', title: 'Venta · Buena Onda', loadComponent: () => import('./sale/sale').then((m) => m.SaleScreen) }
];
