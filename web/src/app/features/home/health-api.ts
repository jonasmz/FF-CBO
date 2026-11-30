import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, timeout } from 'rxjs';
import { SILENT_ERRORS } from '@/app/core/api/error.interceptor';

@Injectable({ providedIn: 'root' })
export class HealthApi {
    private readonly http = inject(HttpClient);

    /** `true` si la API responde y alcanza su base de datos. */
    isReady(): Observable<boolean> {
        return this.http.get('/health/ready', { context: new HttpContext().set(SILENT_ERRORS, true) }).pipe(
            timeout(8000),
            map(() => true),
            catchError(() => of(false))
        );
    }
}
