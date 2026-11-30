export type Role = 'ADMIN' | 'CASHIER';

/** Usuario de la sesión, como lo devuelve `/auth/me`. */
export interface SessionUser {
    userId: number;
    email: string;
    role: Role;
}

/** Respuesta de `/auth/login` y `/auth/refresh`. */
export interface SessionTokens {
    accessToken: string;
    accessTokenExpiresAt: string;
    refreshToken: string;
    refreshTokenExpiresAt: string;
}
