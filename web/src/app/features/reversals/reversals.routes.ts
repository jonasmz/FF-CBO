import { Routes } from '@angular/router';
import { restoreFilters } from '@/app/shared/saved-filters/saved-filters';

/** Pantallas de `/reversals`. */
export const reversalsRoutes: Routes = [{ path: '', title: 'Anulaciones y reintegros · Buena Onda', canActivate: [restoreFilters('reversals')], loadComponent: () => import('./inbox/reversals').then((m) => m.Reversals) }];
