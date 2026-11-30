import { Routes } from '@angular/router';

/** Pantallas de `/catalog`, reservadas a ADMIN por la ruta que las carga. */
export const catalogRoutes: Routes = [
    { path: '', pathMatch: 'full', redirectTo: 'categories' },
    { path: 'categories', title: 'Categorías · Buena Onda', loadComponent: () => import('./categories/categories').then((m) => m.Categories) },
    { path: 'menu-items', title: 'Productos · Buena Onda', loadComponent: () => import('./menu-items/menu-items').then((m) => m.MenuItems) },
    { path: 'tables', title: 'Mesas · Buena Onda', loadComponent: () => import('./tables/tables').then((m) => m.Tables) },
    { path: 'discounts', title: 'Descuentos · Buena Onda', loadComponent: () => import('./discounts/discounts').then((m) => m.Discounts) },
    { path: 'payment-methods', title: 'Medios de pago · Buena Onda', loadComponent: () => import('./payment-methods/payment-methods').then((m) => m.PaymentMethods) }
];
