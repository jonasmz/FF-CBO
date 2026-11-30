import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export interface Supplier {
    id: number;
    name: string;
    contactName: string | null;
    phone: string | null;
    email: string | null;
    address: string | null;
    isActive: boolean;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export type SupplierData = Pick<Supplier, 'name' | 'contactName' | 'phone' | 'email' | 'address'>;

@Injectable({ providedIn: 'root' })
export class SuppliersApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest): Observable<Page<Supplier>> {
        return this.api.getPage<Supplier>('/suppliers', request);
    }

    /** Catálogo completo, incluidos los inactivos, para los selectores. */
    all(): Observable<Supplier[]> {
        return this.api.getAll<Supplier>('/suppliers');
    }

    create(data: SupplierData): Observable<Supplier> {
        return this.api.post<Supplier>('/suppliers', data);
    }

    /** Reemplaza los datos y el estado. */
    update(id: number, changes: SupplierData & Pick<Supplier, 'isActive' | 'version'>): Observable<Supplier> {
        return this.api.put<Supplier>(`/suppliers/${id}`, changes);
    }
}
