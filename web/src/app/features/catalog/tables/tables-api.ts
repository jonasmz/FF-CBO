import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export interface DiningTable {
    id: number;
    tableNumber: number;
    name: string | null;
    capacity: number;
    isActive: boolean;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export type DiningTableData = Pick<DiningTable, 'tableNumber' | 'name' | 'capacity'>;

@Injectable({ providedIn: 'root' })
export class TablesApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest): Observable<Page<DiningTable>> {
        return this.api.getPage<DiningTable>('/tables', request);
    }

    /** Catálogo completo, incluidas las inactivas. */
    all(): Observable<DiningTable[]> {
        return this.api.getAll<DiningTable>('/tables');
    }

    create(data: DiningTableData): Observable<DiningTable> {
        return this.api.post<DiningTable>('/tables', data);
    }

    /** Reemplaza los datos y el estado. */
    update(id: number, changes: DiningTableData & Pick<DiningTable, 'isActive' | 'version'>): Observable<DiningTable> {
        return this.api.put<DiningTable>(`/tables/${id}`, changes);
    }
}
