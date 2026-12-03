import { Routes } from '@angular/router';
import { restoreFilters } from '@/app/shared/saved-filters/saved-filters';

/** Pantallas de `/sales`. */
export const salesRoutes: Routes = [
    { path: '', title: 'Ventas · Buena Onda', canActivate: [restoreFilters('sales')], loadComponent: () => import('./list/sales-list').then((m) => m.SalesList) },
    { path: ':id', title: 'Venta · Buena Onda', loadComponent: () => import('./sale/sale').then((m) => m.SaleScreen) }
];
