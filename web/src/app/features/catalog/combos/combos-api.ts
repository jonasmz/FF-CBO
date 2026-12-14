import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';
import { DiscountType } from '../discounts/discounts-api';

export interface ComboItem {
    menuItemId: number;
    name: string;
    quantity: number;
    unitPrice: number;
    isOffered: boolean;
}

export interface Combo {
    id: number;
    name: string;
    description: string | null;
    discountType: DiscountType;
    /** Porcentaje o importe, según el tipo. */
    discountValue: number;
    isActive: boolean;
    /** Activo y con todos sus productos ofrecidos. */
    isOffered: boolean;
    items: ComboItem[];
    listPrice: number;
    discountAmount: number;
    finalPrice: number;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
    /** Imagen propia; `null` si no tiene. */
    imageUrl: string | null;
}

export type ComboData = Pick<Combo, 'name' | 'description' | 'discountType' | 'discountValue'> & {
    items: Pick<ComboItem, 'menuItemId' | 'quantity'>[];
};

@Injectable({ providedIn: 'root' })
export class CombosApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest): Observable<Page<Combo>> {
        return this.api.getPage<Combo>('/combos', request);
    }

    get(id: number): Observable<Combo> {
        return this.api.get<Combo>(`/combos/${id}`);
    }

    /** Todos los que se ofrecen, para venderlos. */
    offered(): Observable<Combo[]> {
        return this.api.getAll<Combo>('/combos', { offeredOnly: true });
    }

    create(data: ComboData): Observable<Combo> {
        return this.api.post<Combo>('/combos', data);
    }

    /** Carga o reemplaza la imagen (JPEG, PNG o WebP, hasta 2 MB). */
    setImage(id: number, file: File): Observable<Combo> {
        const body = new FormData();

        body.append('file', file);

        return this.api.put<Combo>(`/combos/${id}/image`, body);
    }

    removeImage(id: number): Observable<Combo> {
        return this.api.delete<Combo>(`/combos/${id}/image`);
    }

    /** Reemplaza los datos, los productos y el estado. */
    update(id: number, changes: ComboData & Pick<Combo, 'isActive' | 'version'>): Observable<Combo> {
        return this.api.put<Combo>(`/combos/${id}`, changes);
    }
}
