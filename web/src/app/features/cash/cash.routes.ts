import { Routes } from '@angular/router';

/** Pantallas de `/cash`. */
export const cashRoutes: Routes = [{ path: '', title: 'Caja actual · Buena Onda', loadComponent: () => import('./current/current-cash').then((m) => m.CurrentCash) }];
