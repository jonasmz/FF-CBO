import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, switchMap, timeout } from 'rxjs';
import { SILENT_ERRORS } from '@/app/core/api/error.interceptor';

/** `database` es `null` mientras no se sabe, porque la API no responde. */
export interface SystemHealth {
    api: boolean;
    database: boolean | null;
}

@Injectable({ providedIn: 'root' })
export class HealthApi {
    private readonly http = inject(HttpClient);

    /** `/health/live` dice si la API responde; `/health/ready`, si además alcanza la base de datos. */
    check(): Observable<SystemHealth> {
        return this.responds('/health/live').pipe(switchMap((api) => (api ? this.responds('/health/ready').pipe(map((database) => ({ api, database }))) : of({ api, database: null }))));
    }

    private responds(path: string): Observable<boolean> {
        return this.http.get(path, { context: new HttpContext().set(SILENT_ERRORS, true) }).pipe(
            timeout(8000),
            map(() => true),
            catchError(() => of(false))
        );
    }
}
