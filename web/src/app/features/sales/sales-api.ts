import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';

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

/** Venta completa. Las líneas, los descuentos y los cobros se modelan al mostrarlos. */
export interface Sale extends SaleSummary {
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

    get(id: number): Observable<Sale> {
        return this.api.get<Sale>(`/sales/${id}`);
    }

    open(data: OpenSaleData): Observable<Sale> {
        return this.api.post<Sale>('/sales', data);
    }
}
