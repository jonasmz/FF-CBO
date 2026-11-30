import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export type DiscountType = 'PERCENTAGE' | 'FIXED_AMOUNT';

export const DISCOUNT_TYPE_NAMES: Record<DiscountType, string> = { PERCENTAGE: 'Porcentaje', FIXED_AMOUNT: 'Importe fijo' };

export interface Discount {
    id: number;
    name: string;
    discountType: DiscountType;
    /** Porcentaje o importe, según el tipo. */
    value: number;
    /** `yyyy-MM-dd`, inclusive. */
    startDate: string | null;
    /** `yyyy-MM-dd`, inclusive. */
    endDate: string | null;
    isActive: boolean;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export type DiscountData = Pick<Discount, 'name' | 'discountType' | 'value' | 'startDate' | 'endDate'>;

@Injectable({ providedIn: 'root' })
export class DiscountsApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest): Observable<Page<Discount>> {
        return this.api.getPage<Discount>('/discounts', request);
    }

    /** Todos, incluidos los inactivos. */
    all(): Observable<Discount[]> {
        return this.api.getAll<Discount>('/discounts');
    }

    create(data: DiscountData): Observable<Discount> {
        return this.api.post<Discount>('/discounts', data);
    }

    /** Reemplaza los datos y el estado. */
    update(id: number, changes: DiscountData & Pick<Discount, 'isActive' | 'version'>): Observable<Discount> {
        return this.api.put<Discount>(`/discounts/${id}`, changes);
    }
}
