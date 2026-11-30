import { Routes } from '@angular/router';

/** Pantallas de `/purchasing`, reservadas a ADMIN por la ruta que las carga. */
export const purchasingRoutes: Routes = [
    { path: '', pathMatch: 'full', redirectTo: 'suppliers' },
    { path: 'suppliers', title: 'Proveedores · Buena Onda', loadComponent: () => import('./suppliers/suppliers').then((m) => m.Suppliers) },
    { path: 'orders', title: 'Órdenes de compra · Buena Onda', loadComponent: () => import('./orders/orders').then((m) => m.PurchaseOrders) },
    { path: 'orders/new', title: 'Nueva orden de compra · Buena Onda', loadComponent: () => import('./orders/order-editor').then((m) => m.PurchaseOrderEditor) },
    { path: 'orders/:id', title: 'Orden de compra · Buena Onda', loadComponent: () => import('./orders/order-editor').then((m) => m.PurchaseOrderEditor) }
];
