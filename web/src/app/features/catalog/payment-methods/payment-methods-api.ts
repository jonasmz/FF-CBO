import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export interface PaymentMethod {
    id: number;
    /** La API lo guarda en mayúsculas. */
    code: string;
    name: string;
    affectsCashBalance: boolean;
    isActive: boolean;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export type PaymentMethodData = Pick<PaymentMethod, 'code' | 'name' | 'affectsCashBalance'>;

@Injectable({ providedIn: 'root' })
export class PaymentMethodsApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest): Observable<Page<PaymentMethod>> {
        return this.api.getPage<PaymentMethod>('/payment-methods', request);
    }

    /** Todos, incluidos los inactivos. */
    all(): Observable<PaymentMethod[]> {
        return this.api.getAll<PaymentMethod>('/payment-methods');
    }

    create(data: PaymentMethodData): Observable<PaymentMethod> {
        return this.api.post<PaymentMethod>('/payment-methods', data);
    }

    /** Reemplaza los datos y el estado. */
    update(id: number, changes: PaymentMethodData & Pick<PaymentMethod, 'isActive' | 'version'>): Observable<PaymentMethod> {
        return this.api.put<PaymentMethod>(`/payment-methods/${id}`, changes);
    }
}
