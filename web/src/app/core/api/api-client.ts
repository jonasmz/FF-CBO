import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { EMPTY, Observable, expand, reduce } from 'rxjs';
import { MAX_PAGE_SIZE, Page, PageRequest } from './page';

/** Filtros de una consulta. Los valores vacíos no se envían. */
export type Query = Record<string, string | number | boolean | null | undefined>;

const BASE_URL = '/api/v1';

/** Acceso a la API. Las rutas son relativas a `/api/v1` y los errores llegan como `ApiError`. */
@Injectable({ providedIn: 'root' })
export class ApiClient {
    private readonly http = inject(HttpClient);

    get<T>(path: string, query: Query = {}, context?: HttpContext): Observable<T> {
        return this.http.get<T>(BASE_URL + path, { params: toParams(query), context });
    }

    /** Descarga un archivo; el nombre propuesto por el servidor queda en `Content-Disposition`. */
    getBlob(path: string, query: Query = {}): Observable<Blob> {
        return this.http.get(BASE_URL + path, { params: toParams(query), responseType: 'blob' });
    }

    post<T>(path: string, body: unknown = null, context?: HttpContext): Observable<T> {
        return this.http.post<T>(BASE_URL + path, body, { context });
    }

    put<T>(path: string, body: unknown): Observable<T> {
        return this.http.put<T>(BASE_URL + path, body);
    }

    delete<T>(path: string, query: Query = {}): Observable<T> {
        return this.http.delete<T>(BASE_URL + path, { params: toParams(query) });
    }

    getPage<T>(path: string, request: PageRequest, query: Query = {}): Observable<Page<T>> {
        return this.get<Page<T>>(path, { ...query, page: request.page, pageSize: request.pageSize });
    }

    /** Recorre todas las páginas de un listado, para los selectores que necesitan el catálogo completo. */
    getAll<T>(path: string, query: Query = {}): Observable<T[]> {
        const load = (page: number) => this.getPage<T>(path, { page, pageSize: MAX_PAGE_SIZE }, query);

        return load(1).pipe(
            expand((result, index) => (result.items.length > 0 && (index + 1) * MAX_PAGE_SIZE < result.total ? load(index + 2) : EMPTY)),
            reduce((all, result) => all.concat(result.items), [] as T[])
        );
    }
}

function toParams(query: Query): HttpParams {
    let params = new HttpParams();

    for (const [name, value] of Object.entries(query)) {
        if (value !== null && value !== undefined && value !== '') {
            params = params.set(name, value);
        }
    }

    return params;
}
