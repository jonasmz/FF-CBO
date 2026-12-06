import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';

export interface SalesReport {
    from: string;
    to: string;
    days: number;
    totals: {
        salesCount: number;
        subtotalAmount: number;
        discountAmount: number;
        totalAmount: number;
        voidCount: number;
        voidAmount: number;
        courtesyCount: number;
        courtesyAmount: number;
        refundCount: number;
        refundAmount: number;
        netSalesAmount: number;
        averageTicketAmount: number;
        averageDailyAmount: number;
    };
    topProducts: { menuItemId: number; name: string; quantity: number; amount: number }[];
    dailySales: { date: string; salesCount: number; totalAmount: number }[];
    comparison: SalesComparison | null;
}

export interface SalesIndicator {
    key: string;
    higherIsBetter: boolean;
    current: number;
    previous: number;
    delta: number;
    deltaPercent: number | null;
}

export interface SalesComparison {
    previousFrom: string;
    previousTo: string;
    indicators: SalesIndicator[];
}

@Injectable({ providedIn: 'root' })
export class ReportsApi {
    private readonly api = inject(ApiClient);

    sales(from: string, to: string, compare = false): Observable<SalesReport> {
        return this.api.get<SalesReport>('/reports/sales', { from, to, compare: compare ? 'true' : undefined });
    }

    exportSales(from: string, to: string): Observable<Blob> {
        return this.api.getBlob('/reports/sales/export', { from, to });
    }
}
