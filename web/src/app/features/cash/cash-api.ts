import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { CashSession } from '@/app/core/cash/cash-session';

@Injectable({ providedIn: 'root' })
export class CashApi {
    private readonly api = inject(ApiClient);

    open(openingAmount: number): Observable<CashSession> {
        return this.api.post<CashSession>('/cash-sessions', { openingAmount });
    }
}
