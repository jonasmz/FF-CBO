import { Router, UrlTree } from '@angular/router';

/** Inicio de sesión que vuelve después a la ruta pedida. */
export function loginTree(router: Router, returnUrl: string): UrlTree {
    const target = safeReturnUrl(returnUrl);

    return router.createUrlTree(['/auth/login'], { queryParams: target === '/' ? {} : { returnUrl: target } });
}

/** Solo admite rutas internas que no sean de acceso; cualquier otra lleva al inicio (RU-01-08). */
export function safeReturnUrl(url: string | null | undefined): string {
    const internal = !!url && url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/\\');

    return internal && !url.startsWith('/auth/') ? url : '/';
}
