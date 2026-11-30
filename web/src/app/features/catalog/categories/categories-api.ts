import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export interface Category {
    id: number;
    name: string;
    description: string | null;
    isActive: boolean;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export type CategoryData = Pick<Category, 'name' | 'description'>;

@Injectable({ providedIn: 'root' })
export class CategoriesApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest): Observable<Page<Category>> {
        return this.api.getPage<Category>('/categories', request);
    }

    /** Catálogo completo, incluidas las inactivas, para los selectores. */
    all(): Observable<Category[]> {
        return this.api.getAll<Category>('/categories');
    }

    create(data: CategoryData): Observable<Category> {
        return this.api.post<Category>('/categories', data);
    }

    /** Reemplaza los datos y el estado. */
    update(id: number, changes: CategoryData & Pick<Category, 'isActive' | 'version'>): Observable<Category> {
        return this.api.put<Category>(`/categories/${id}`, changes);
    }
}
