import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from './auth.service';
import { loginTree, safeReturnUrl } from './return-url';
import { Role } from './session';
import { SessionStore } from './session-store';

/** Exige sesión iniciada. Si hay una guardada que no se pudo recuperar, la conserva y muestra el error. */
export const authenticatedGuard: CanActivateFn = (_route, state) => {
    const session = inject(SessionStore);
    const router = inject(Router);
    const decide = () => {
        if (session.user()) {
            return true;
        }

        return session.refreshToken ? router.parseUrl('/error') : loginTree(router, state.url);
    };

    if (session.user() || !session.refreshToken) {
        return decide();
    }

    return inject(AuthService).restore().pipe(map(decide));
};

/** Evita iniciar sesión sobre otra ya abierta. */
export const anonymousGuard: CanActivateFn = (route) => {
    const session = inject(SessionStore);
    const router = inject(Router);
    const decide = () => (session.user() ? router.parseUrl(safeReturnUrl(route.queryParamMap.get('returnUrl'))) : true);

    if (session.user() || !session.refreshToken) {
        return decide();
    }

    return inject(AuthService).restore().pipe(map(decide));
};

/** Va después de `authenticatedGuard` (RU-01-09). */
export function roleGuard(...roles: Role[]): CanActivateFn {
    return () => {
        const user = inject(SessionStore).user();

        return (!!user && roles.includes(user.role)) || inject(Router).parseUrl('/access-denied');
    };
}
