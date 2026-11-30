import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { SessionStore } from './session-store';

describe('authInterceptor', () => {
    afterEach(() => localStorage.clear());

    it('renueva una sola vez ante varias solicitudes con el token vencido', async () => {
        TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()] });
        const http = TestBed.inject(HttpClient);
        const backend = TestBed.inject(HttpTestingController);
        TestBed.inject(SessionStore).setTokens(tokens('vencido', -1_000));

        for (const url of ['/api/v1/a', '/api/v1/b', '/api/v1/c']) {
            http.get(url).subscribe();
        }

        backend.expectOne('/api/v1/auth/refresh').flush(tokens('nuevo', 900_000));
        await new Promise((resolve) => setTimeout(resolve));

        const requests = backend.match(() => true);

        expect(requests.map((request) => request.request.headers.get('Authorization'))).toEqual(['Bearer nuevo', 'Bearer nuevo', 'Bearer nuevo']);
        backend.verify();
    });
});

function tokens(accessToken: string, expiresInMs: number) {
    const expiresAt = new Date(Date.now() + expiresInMs).toISOString();

    return { accessToken, accessTokenExpiresAt: expiresAt, refreshToken: `refresh-${accessToken}`, refreshTokenExpiresAt: expiresAt };
}
