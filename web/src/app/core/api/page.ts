/** Respuesta de los listados de la API. */
export interface Page<T> {
    items: T[];
    total: number;
}

export interface PageRequest {
    page: number;
    pageSize: number;
}

/** Máximo `pageSize` que admite la API. */
export const MAX_PAGE_SIZE = 100;
