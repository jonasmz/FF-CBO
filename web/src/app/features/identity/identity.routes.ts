import { Routes } from '@angular/router';
import { anonymousGuard } from '@/app/core/auth/guards';

/** Pantallas de acceso, fuera del layout. */
export const identityRoutes: Routes = [{ path: 'login', title: 'Iniciar sesión · Buena Onda', canActivate: [anonymousGuard], loadComponent: () => import('./login/login').then((m) => m.Login) }];
