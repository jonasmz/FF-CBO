import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';

export type AdjustmentType = 'PRODUCT_VOID' | 'COURTESY';

export type ReversalStatus = 'PENDING' | 'CONFIRMED' | 'CANCELLED';

/** Anulación o cortesía. `saleItemId` y `quantity` son `null` en una cortesía de la venta completa. */
export interface Adjustment {
    id: number;
    saleId: number;
    saleItemId: number | null;
    adjustmentType: AdjustmentType;
    quantity: number | null;
    amount: number;
    restock: boolean;
    reason: string;
    status: ReversalStatus;
    createdByUserId: number;
    createdAt: string;
}

/** El importe no se envía: lo calcula la API (RU-06-04). */
export type AdjustmentData = Pick<Adjustment, 'adjustmentType' | 'saleItemId' | 'quantity' | 'restock' | 'reason'>;

@Injectable({ providedIn: 'root' })
export class AdjustmentsApi {
    private readonly api = inject(ApiClient);

    /** Todos los de la venta, del más reciente al más antiguo. */
    forSale(saleId: number): Observable<Adjustment[]> {
        return this.api.getAll<Adjustment>('/adjustments', { saleId });
    }

    request(saleId: number, data: AdjustmentData): Observable<Adjustment> {
        return this.api.post<Adjustment>(`/sales/${saleId}/adjustments`, data);
    }

    cancel(id: number): Observable<Adjustment> {
        return this.api.post<Adjustment>(`/adjustments/${id}/cancel`);
    }
}
