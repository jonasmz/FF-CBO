import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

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

export interface SalePaymentLine {
    id: number;
    paidAt: string;
    paymentMethodId: number;
    paymentMethodName: string;
    amount: number;
    reference: string | null;
    userId: number;
    userName: string;
    cashRegisterSessionId: number;
}

export interface SalePaymentsEntry {
    id: number;
    number: number;
    date: string;
    saleType: string;
    tableNumber: number | null;
    employeeId: number | null;
    employeeName: string | null;
    status: 'OPEN' | 'COMPLETED' | 'CANCELLED';
    totalAmount: number;
    adjustedAmount: number;
    paidAmount: number;
    refundedAmount: number;
    balanceAmount: number;
    hasDebt: boolean;
    payments: SalePaymentLine[];
}

/** Filtros del informe de ventas y cobros, además del rango. */
export interface SalesPaymentsFilter {
    status: string | null;
    withDebt: boolean;
    paymentMethodId: number | null;
    employeeId: number | null;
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

    salesPayments(range: { from: string; to: string }, filter: SalesPaymentsFilter, request: PageRequest): Observable<Page<SalePaymentsEntry>> {
        return this.api.getPage<SalePaymentsEntry>('/reports/sales-payments', request, { ...range, ...salesPaymentsQuery(filter) });
    }

    exportSalesPayments(range: { from: string; to: string }, filter: SalesPaymentsFilter, format: 'xlsx' | 'pdf'): Observable<Blob> {
        return this.api.getBlob('/reports/sales-payments/export', { ...range, ...salesPaymentsQuery(filter), format });
    }
}

function salesPaymentsQuery(filter: SalesPaymentsFilter) {
    return { status: filter.status, withDebt: filter.withDebt ? true : null, paymentMethodId: filter.paymentMethodId, employeeId: filter.employeeId };
}
