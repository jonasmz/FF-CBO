import { Injectable, signal } from '@angular/core';
import { SessionTokens, SessionUser } from './session';

export const REFRESH_TOKEN_KEY = 'buena-onda.refresh-token';

/** Sesión actual. El access token vive en memoria; el refresh token, en `localStorage` (RU-01-01). */
@Injectable({ providedIn: 'root' })
export class SessionStore {
    private readonly currentUser = signal<SessionUser | null>(null);
    private currentAccessToken: string | null = null;
    private accessTokenExpiresAt = 0;

    /** `null` sin sesión iniciada. */
    readonly user = this.currentUser.asReadonly();

    get accessToken(): string | null {
        return this.currentAccessToken;
    }

    get refreshToken(): string | null {
        return localStorage.getItem(REFRESH_TOKEN_KEY);
    }

    /** También es `true` si no hay access token. */
    accessTokenExpiresWithin(milliseconds: number): boolean {
        return this.currentAccessToken === null || this.accessTokenExpiresAt - Date.now() < milliseconds;
    }

    setTokens(tokens: SessionTokens): void {
        this.currentAccessToken = tokens.accessToken;
        this.accessTokenExpiresAt = Date.parse(tokens.accessTokenExpiresAt);
        localStorage.setItem(REFRESH_TOKEN_KEY, tokens.refreshToken);
    }

    setUser(user: SessionUser): void {
        this.currentUser.set(user);
    }

    clear(): void {
        this.currentAccessToken = null;
        localStorage.removeItem(REFRESH_TOKEN_KEY);
        this.currentUser.set(null);
    }
}
