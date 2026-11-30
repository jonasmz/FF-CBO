import { Routes } from '@angular/router';

/** Pantallas de acceso, fuera del layout. */
export const identityRoutes: Routes = [{ path: 'login', title: 'Iniciar sesión · Buena Onda', loadComponent: () => import('./login/login').then((m) => m.Login) }];
