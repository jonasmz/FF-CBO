import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';
import { CashSession } from '@/app/core/cash/cash-session';

/** Los movimientos manuales; los demás asientos los genera la operación. */
export type CashMovementType = 'CASH_IN' | 'CASH_OUT';

export type CashEntryType = CashMovementType | 'SALE' | 'PRODUCT_VOID' | 'COURTESY' | 'REFUND';

/** Asiento de caja; `amount` es negativo cuando resta. Solo los movimientos manuales tienen motivo. */
export interface CashEntry {
    id: number;
    cashRegisterSessionId: number;
    entryType: CashEntryType;
    amount: number;
    description: string | null;
    saleId: number | null;
    saleAdjustmentId: number | null;
    saleRefundId: number | null;
    recordedByUserId: number;
    occurredAt: string;
}

/** `amount` siempre es positivo: el tipo define si suma o resta. */
export interface CashMovement {
    entryType: CashMovementType;
    amount: number;
    description: string;
}

/** La sesión cambió desde que se leyó: ya no admite operaciones. */
export const SESSION_GONE_CODES = ['cash.session_closed', 'cash.session_not_found'];

@Injectable({ providedIn: 'root' })
export class CashApi {
    private readonly api = inject(ApiClient);

    open(openingAmount: number): Observable<CashSession> {
        return this.api.post<CashSession>('/cash-sessions', { openingAmount });
    }

    /** Asientos de la sesión, del más reciente al más antiguo. */
    entries(sessionId: number, request: PageRequest): Observable<Page<CashEntry>> {
        return this.api.getPage<CashEntry>(`/cash-sessions/${sessionId}/entries`, request);
    }

    recordMovement(sessionId: number, movement: CashMovement): Observable<CashEntry> {
        return this.api.post<CashEntry>(`/cash-sessions/${sessionId}/movements`, movement);
    }

    /** Devuelve la sesión cerrada, con lo esperado, lo contado y la diferencia. */
    close(sessionId: number, countedAmount: number): Observable<CashSession> {
        return this.api.post<CashSession>(`/cash-sessions/${sessionId}/close`, { countedAmount });
    }
}
