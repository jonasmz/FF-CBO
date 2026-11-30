import { Routes } from '@angular/router';

/** Pantallas de `/sales`. */
export const salesRoutes: Routes = [{ path: ':id', title: 'Venta · Buena Onda', loadComponent: () => import('./sale/sale').then((m) => m.SaleScreen) }];
