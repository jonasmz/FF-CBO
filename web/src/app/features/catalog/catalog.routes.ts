import { Routes } from '@angular/router';

/** Pantallas de `/catalog`, reservadas a ADMIN por la ruta que las carga. */
export const catalogRoutes: Routes = [
    { path: '', pathMatch: 'full', redirectTo: 'categories' },
    { path: 'categories', title: 'Categorías · Buena Onda', loadComponent: () => import('./categories/categories').then((m) => m.Categories) },
    { path: 'tables', title: 'Mesas · Buena Onda', loadComponent: () => import('./tables/tables').then((m) => m.Tables) }
];
