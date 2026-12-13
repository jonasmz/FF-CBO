import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export type SaleType = 'TABLE' | 'DIRECT';

export type SaleStatus = 'OPEN' | 'COMPLETED' | 'CANCELLED';

/** Mesa del salón; las inactivas solo llegan si conservan una venta abierta (RU-05-02). */
export interface TableOccupancy {
    tableId: number;
    tableNumber: number;
    name: string | null;
    capacity: number;
    isActive: boolean;
    isOccupied: boolean;
    openSaleId: number | null;
}

/** Venta con sus totales, como la devuelven el listado y la consulta. */
export interface SaleSummary {
    id: number;
    saleType: SaleType;
    status: SaleStatus;
    tableId: number | null;
    employeeId: number | null;
    createdByUserId: number;
    subtotalAmount: number;
    discountAmount: number;
    totalAmount: number;
    paidAmount: number;
    balanceAmount: number;
    openedAt: string;
    completedAt: string | null;
    cancelledAt: string | null;
}

/** Línea de una venta, con el nombre y el precio copiados al cargarla. */
export interface SaleItem {
    id: number;
    menuItemId: number;
    itemName: string;
    quantity: number;
    unitPrice: number;
    lineTotalAmount: number;
    notes: string | null;
    /** El combo de la venta al que pertenece; `null` si es una línea suelta. */
    saleComboId: number | null;
}

/** Combo cargado en la venta: `listAmount` suma sus líneas y `totalAmount` le resta el descuento. */
export interface SaleCombo {
    saleComboId: number;
    comboId: number;
    name: string;
    quantity: number;
    listAmount: number;
    discountAmount: number;
    totalAmount: number;
}

export interface SaleDiscount {
    discountId: number;
    name: string;
    appliedAmount: number;
}

/** Cobro registrado; `amount` es lo aplicado a la venta, sin el vuelto. */
export interface Payment {
    id: number;
    paymentMethodId: number;
    amount: number;
    reference: string | null;
    paidAt: string;
}

/** Venta completa. */
export interface Sale extends SaleSummary {
    items: SaleItem[];
    combos: SaleCombo[];
    discounts: SaleDiscount[];
    payments: Payment[];
    notes: string | null;
    cancellationReason: string | null;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

/** `tableId` es obligatorio en `TABLE` y no se admite en `DIRECT`. */
export interface OpenSaleData {
    saleType: SaleType;
    tableId: number | null;
    employeeId: number | null;
}

/** Los precios no se envían: salen del producto (RU-05-04). */
export interface SaleItemData {
    quantity: number;
    notes: string | null;
}

/** `version` es la de la venta que se leyó (RU-05-15). */
export interface SaleDetailsData {
    employeeId: number | null;
    notes: string | null;
    version: string;
}

/** Filtros combinables del listado. `from` (incluido) y `to` (excluido) son instantes ISO 8601 sobre la apertura. */
export interface SaleFilter {
    status: SaleStatus | null;
    tableId: number | null;
    employeeId: number | null;
    /** `true`: solo completadas con saldo pendiente. */
    withDebt: boolean | null;
    /** `true`: solo ventas con alguna cortesía confirmada. */
    withCourtesy: boolean | null;
    from: string | null;
    to: string | null;
}

export type PaymentData = Pick<Payment, 'paymentMethodId' | 'amount' | 'reference'>;

@Injectable({ providedIn: 'root' })
export class SalesApi {
    private readonly api = inject(ApiClient);

    /** Todas las mesas del salón, por número. */
    occupancy(): Observable<TableOccupancy[]> {
        return this.api.getAll<TableOccupancy>('/tables/occupancy');
    }

    /** Todas las ventas abiertas, de mesa y directas. */
    openSales(): Observable<SaleSummary[]> {
        return this.api.getAll<SaleSummary>('/sales', { status: 'OPEN' });
    }

    /** De la abierta más recientemente a la más antigua. */
    list(request: PageRequest, filter: SaleFilter): Observable<Page<SaleSummary>> {
        return this.api.getPage<SaleSummary>('/sales', request, { ...filter });
    }

    get(id: number): Observable<Sale> {
        return this.api.get<Sale>(`/sales/${id}`);
    }

    open(data: OpenSaleData): Observable<Sale> {
        return this.api.post<Sale>('/sales', data);
    }

    /** Reemplaza el empleado y las observaciones. */
    update(id: number, data: SaleDetailsData): Observable<Sale> {
        return this.api.put<Sale>(`/sales/${id}`, data);
    }

    addCombo(saleId: number, comboId: number, quantity: number): Observable<Sale> {
        return this.api.post<Sale>(`/sales/${saleId}/combos`, { comboId, quantity });
    }

    updateCombo(saleId: number, saleComboId: number, quantity: number): Observable<Sale> {
        return this.api.put<Sale>(`/sales/${saleId}/combos/${saleComboId}`, { quantity });
    }

    removeCombo(saleId: number, saleComboId: number): Observable<Sale> {
        return this.api.delete<Sale>(`/sales/${saleId}/combos/${saleComboId}`);
    }

    addItem(saleId: number, item: SaleItemData & Pick<SaleItem, 'menuItemId'>): Observable<Sale> {
        return this.api.post<Sale>(`/sales/${saleId}/items`, item);
    }

    updateItem(saleId: number, itemId: number, data: SaleItemData & { version: string }): Observable<Sale> {
        return this.api.put<Sale>(`/sales/${saleId}/items/${itemId}`, data);
    }

    removeItem(saleId: number, itemId: number): Observable<Sale> {
        return this.api.delete<Sale>(`/sales/${saleId}/items/${itemId}`);
    }

    applyDiscount(saleId: number, discountId: number): Observable<Sale> {
        return this.api.post<Sale>(`/sales/${saleId}/discounts`, { discountId });
    }

    removeDiscount(saleId: number, discountId: number): Observable<Sale> {
        return this.api.delete<Sale>(`/sales/${saleId}/discounts/${discountId}`);
    }

    pay(saleId: number, payment: PaymentData): Observable<Sale> {
        return this.api.post<Sale>(`/sales/${saleId}/payments`, payment);
    }

    complete(saleId: number): Observable<Sale> {
        return this.api.post<Sale>(`/sales/${saleId}/complete`);
    }

    cancel(saleId: number, reason: string): Observable<Sale> {
        return this.api.post<Sale>(`/sales/${saleId}/cancel`, { reason });
    }
}
