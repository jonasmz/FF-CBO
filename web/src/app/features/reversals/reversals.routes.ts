import { Routes } from '@angular/router';

/** Pantallas de `/reversals`. */
export const reversalsRoutes: Routes = [{ path: '', title: 'Anulaciones y reintegros · Buena Onda', loadComponent: () => import('./inbox/reversals').then((m) => m.Reversals) }];
