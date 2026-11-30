import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export interface MenuItem {
    id: number;
    categoryId: number;
    sku: string | null;
    name: string;
    description: string | null;
    price: number;
    isAvailable: boolean;
    /** Disponible y con su categoría activa. */
    isOffered: boolean;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export type MenuItemData = Pick<MenuItem, 'categoryId' | 'sku' | 'name' | 'description' | 'price'>;

export interface MenuItemFilter {
    categoryId: number | null;
    search: string;
    isOffered: boolean | null;
}

@Injectable({ providedIn: 'root' })
export class MenuItemsApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest, filter: MenuItemFilter): Observable<Page<MenuItem>> {
        return this.api.getPage<MenuItem>('/menu-items', request, { ...filter });
    }

    get(id: number): Observable<MenuItem> {
        return this.api.get<MenuItem>(`/menu-items/${id}`);
    }

    /** Todos los productos ofrecidos, para venderlos. */
    offered(): Observable<MenuItem[]> {
        return this.api.getAll<MenuItem>('/menu-items', { isOffered: true });
    }

    create(data: MenuItemData): Observable<MenuItem> {
        return this.api.post<MenuItem>('/menu-items', data);
    }

    /** Reemplaza los datos; la disponibilidad cambia aparte. */
    update(id: number, changes: MenuItemData & Pick<MenuItem, 'version'>): Observable<MenuItem> {
        return this.api.put<MenuItem>(`/menu-items/${id}`, changes);
    }

    setAvailability(id: number, isAvailable: boolean): Observable<MenuItem> {
        return this.api.put<MenuItem>(`/menu-items/${id}/availability`, { isAvailable });
    }
}
