import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';
import { ReversalStatus } from './adjustments-api';

export interface RefundItem {
    id: number;
    saleItemId: number;
    quantity: number;
    unitAmount: number;
    amount: number;
    restock: boolean;
}

/** Dinero devuelto al confirmar un reintegro; `amount` es positivo. */
export interface RefundPayment {
    id: number;
    paymentMethodId: number;
    amount: number;
    reference: string | null;
    refundedAt: string;
}

export interface Refund {
    id: number;
    saleId: number;
    totalAmount: number;
    reason: string;
    status: ReversalStatus;
    createdByUserId: number;
    createdAt: string;
    items: RefundItem[];
    /** Solo en los confirmados. */
    payments: RefundPayment[];
}

export interface RefundData {
    reason: string;
    items: Pick<RefundItem, 'saleItemId' | 'quantity' | 'unitAmount' | 'restock'>[];
    /** Solo sin aprobación obligatoria: el reintegro se confirma al crearlo con estas devoluciones. */
    payments?: RefundPaymentData[] | null;
}

/** Dinero que se devuelve por un medio de pago; las devoluciones suman el total. */
export interface RefundPaymentData {
    paymentMethodId: number;
    amount: number;
    reference: string | null;
}

@Injectable({ providedIn: 'root' })
export class RefundsApi {
    private readonly api = inject(ApiClient);

    /** Todos los de la venta, del más reciente al más antiguo. */
    forSale(saleId: number): Observable<Refund[]> {
        return this.api.getAll<Refund>('/refunds', { saleId });
    }

    /** Del más reciente al más antiguo; sin estado, todos. */
    list(request: PageRequest, status: ReversalStatus | null): Observable<Page<Refund>> {
        return this.api.getPage<Refund>('/refunds', request, { status });
    }

    request(saleId: number, data: RefundData): Observable<Refund> {
        return this.api.post<Refund>(`/sales/${saleId}/refunds`, data);
    }

    confirm(id: number, payments: RefundPaymentData[]): Observable<Refund> {
        return this.api.post<Refund>(`/refunds/${id}/confirm`, { payments });
    }

    cancel(id: number): Observable<Refund> {
        return this.api.post<Refund>(`/refunds/${id}/cancel`);
    }
}
