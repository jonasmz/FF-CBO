import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';
import { ReportRange } from './report-range';

export interface SalesReport {
    from: string;
    to: string;
    fromTime: string | null;
    toTime: string | null;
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
        /** `null` con horas en el rango: un día parcial no es comparable con uno completo (RN-11-30). */
        averageDailyAmount: number | null;
        activeDays: number;
        averageActiveDayAmount: number | null;
    };
    topProducts: { menuItemId: number; name: string; quantity: number; amount: number }[];
    dailySales: { date: string; salesCount: number; totalAmount: number }[];
    breakdowns: SalesBreakdowns;
    comparison: SalesComparison | null;
}

export interface BreakdownLine {
    key: string;
    label: string;
    salesCount: number;
    netAmount: number;
}

export interface SalesBreakdowns {
    bySaleType: BreakdownLine[];
    byEmployee: BreakdownLine[];
    byPaymentMethod: BreakdownLine[];
    byHour: BreakdownLine[];
    byWeekday: BreakdownLine[];
    byCategory: { categoryId: number; name: string; quantity: number; amount: number }[];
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
    previousFromTime: string | null;
    previousToTime: string | null;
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

export interface CollectionsReport {
    from: string;
    to: string;
    days: number;
    collected: { paidAmount: number; refundedAmount: number; netAmount: number };
    byPaymentMethod: { paymentMethodId: number; name: string; paidAmount: number; refundedAmount: number; netAmount: number }[];
    byDay: { date: string; paidAmount: number; refundedAmount: number; netAmount: number }[];
    debt: {
        asOf: string;
        openCount: number;
        openAmount: number;
        byAge: { key: string; label: string; count: number; amount: number }[];
        byEmployee: { key: string; label: string; count: number; amount: number }[];
        generatedCount: number;
        generatedAmount: number;
        debtCollectedAmount: number;
        collectedFromPeriodSales: number;
        periodNetSales: number;
        /** Fracción (0,85 = 85 %); null si la venta neta es 0. */
        collectionRate: number | null;
    };
}

export interface CashReport {
    from: string;
    to: string;
    sessionCount: number;
    shortageAmount: number;
    surplusAmount: number;
    netDifferenceAmount: number;
    sessions: {
        id: number;
        openedAt: string;
        closedAt: string;
        openedByUserName: string;
        closedByUserName: string;
        openingAmount: number;
        expectedClosingAmount: number;
        countedClosingAmount: number;
        differenceAmount: number;
    }[];
    manualMovements: { userId: number; userName: string; cashInCount: number; cashInAmount: number; cashOutCount: number; cashOutAmount: number }[];
}

export interface PurchasesReport {
    from: string;
    to: string;
    orderCount: number;
    totalAmount: number;
    suppliers: { supplierId: number; name: string; orderCount: number; amount: number }[];
    ingredients: { ingredientId: number; name: string; baseUnit: string; quantity: number; amount: number }[];
    /** `marginPercent` ya viene en porcentaje (65,5 = 65,5 %); null sin receta o con un ingrediente sin costo. */
    margins: { menuItemId: number; name: string; price: number; costAmount: number | null; marginAmount: number | null; marginPercent: number | null }[];
}

@Injectable({ providedIn: 'root' })
export class ReportsApi {
    private readonly api = inject(ApiClient);

    sales(range: ReportRange, compare = false): Observable<SalesReport> {
        return this.api.get<SalesReport>('/reports/sales', { ...range, compare: compare ? 'true' : undefined });
    }

    exportOverview(range: ReportRange, format: 'xlsx' | 'pdf'): Observable<Blob> {
        return this.api.getBlob('/reports/overview/export', { ...range, format });
    }

    exportSalesSummary(range: ReportRange, format: 'xlsx' | 'pdf'): Observable<Blob> {
        return this.api.getBlob('/reports/sales-summary/export', { ...range, format });
    }

    collections(range: ReportRange): Observable<CollectionsReport> {
        return this.api.get<CollectionsReport>('/reports/collections', { ...range });
    }

    cash(range: ReportRange): Observable<CashReport> {
        return this.api.get<CashReport>('/reports/cash', { ...range });
    }

    purchases(range: ReportRange): Observable<PurchasesReport> {
        return this.api.get<PurchasesReport>('/reports/purchases', { ...range });
    }

    exportDebts(format: 'xlsx' | 'pdf'): Observable<Blob> {
        return this.api.getBlob('/reports/debts/export', { format });
    }

    salesPayments(range: ReportRange, filter: SalesPaymentsFilter, request: PageRequest): Observable<Page<SalePaymentsEntry>> {
        return this.api.getPage<SalePaymentsEntry>('/reports/sales-payments', request, { ...range, ...salesPaymentsQuery(filter) });
    }

    exportSalesPayments(range: ReportRange, filter: SalesPaymentsFilter, format: 'xlsx' | 'pdf'): Observable<Blob> {
        return this.api.getBlob('/reports/sales-payments/export', { ...range, ...salesPaymentsQuery(filter), format });
    }
}

function salesPaymentsQuery(filter: SalesPaymentsFilter) {
    return { status: filter.status, withDebt: filter.withDebt ? true : null, paymentMethodId: filter.paymentMethodId, employeeId: filter.employeeId };
}
