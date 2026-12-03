import { Routes } from '@angular/router';
import { roleGuard } from '@/app/core/auth/guards';

/** Pantallas de `/cash`. */
export const cashRoutes: Routes = [
    { path: '', title: 'Caja actual · Buena Onda', loadComponent: () => import('./current/current-cash').then((m) => m.CurrentCash) },
    { path: 'sessions', title: 'Historial de cajas · Buena Onda', canActivate: [roleGuard('ADMIN')], loadComponent: () => import('./history/cash-history').then((m) => m.CashHistory) },
    { path: 'sessions/:id', title: 'Detalle de caja · Buena Onda', canActivate: [roleGuard('ADMIN', 'CASHIER')], loadComponent: () => import('./history/cash-session-detail').then((m) => m.CashSessionDetail) }
];
