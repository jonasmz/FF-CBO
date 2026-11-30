import { Routes } from '@angular/router';
import { anonymousGuard } from '@/app/core/auth/guards';

/** Pantallas de acceso, fuera del layout. La recuperación queda abierta aunque haya sesión. */
export const identityRoutes: Routes = [
    { path: 'login', title: 'Iniciar sesión · Buena Onda', canActivate: [anonymousGuard], loadComponent: () => import('./login/login').then((m) => m.Login) },
    { path: 'forgot-password', title: 'Recuperar contraseña · Buena Onda', loadComponent: () => import('./forgot-password/forgot-password').then((m) => m.ForgotPassword) },
    { path: 'reset-password', title: 'Nueva contraseña · Buena Onda', loadComponent: () => import('./reset-password/reset-password').then((m) => m.ResetPassword) }
];
