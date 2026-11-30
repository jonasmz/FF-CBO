import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export type PurchaseOrderStatus = 'DRAFT' | 'ORDERED' | 'RECEIVED' | 'CANCELLED';

/** Cabecera de una orden, como aparece en el listado. */
export interface PurchaseOrderSummary {
    id: number;
    supplierId: number;
    orderNumber: string | null;
    /** `yyyy-MM-dd`. */
    orderDate: string;
    status: PurchaseOrderStatus;
    totalAmount: number;
    notes: string | null;
    createdByUserId: number;
    receivedAt: string | null;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export interface PurchaseOrderItem {
    id: number;
    ingredientId: number;
    /** En la unidad base del ingrediente, igual que el precio. */
    quantity: number;
    unitPrice: number;
    lineTotalAmount: number;
}

export interface PurchaseOrder extends PurchaseOrderSummary {
    items: PurchaseOrderItem[];
}

export interface PurchaseOrderData {
    supplierId: number;
    orderNumber: string | null;
    orderDate: string;
    notes: string | null;
    items: Pick<PurchaseOrderItem, 'ingredientId' | 'quantity' | 'unitPrice'>[];
}

export type PurchaseOrderTransition = 'order' | 'receive' | 'cancel';

@Injectable({ providedIn: 'root' })
export class PurchaseOrdersApi {
    private readonly api = inject(ApiClient);

    /** De la fecha más reciente a la más antigua, sin las líneas. */
    list(request: PageRequest): Observable<Page<PurchaseOrderSummary>> {
        return this.api.getPage<PurchaseOrderSummary>('/purchase-orders', request);
    }

    get(id: number): Observable<PurchaseOrder> {
        return this.api.get<PurchaseOrder>(`/purchase-orders/${id}`);
    }

    /** Se crea en `DRAFT`. */
    create(data: PurchaseOrderData): Observable<PurchaseOrder> {
        return this.api.post<PurchaseOrder>('/purchase-orders', data);
    }

    /** Reemplaza la cabecera y las líneas de un borrador. */
    update(id: number, changes: PurchaseOrderData & Pick<PurchaseOrder, 'version'>): Observable<PurchaseOrder> {
        return this.api.put<PurchaseOrder>(`/purchase-orders/${id}`, changes);
    }

    transition(id: number, action: PurchaseOrderTransition): Observable<PurchaseOrder> {
        return this.api.post<PurchaseOrder>(`/purchase-orders/${id}/${action}`);
    }
}
