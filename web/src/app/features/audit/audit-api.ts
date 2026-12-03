import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export interface AuditEvent {
    id: number;
    /** `null` si el autor fue el sistema o el usuario ya no existe. */
    userId: number | null;
    actorType: 'USER' | 'SYSTEM';
    eventType: string;
    entityType: string;
    entityId: number | null;
    operationId: string | null;
    oldValues: unknown;
    newValues: unknown;
    metadata: unknown;
    ipAddress: string | null;
    userAgent: string | null;
    occurredAt: string;
    /** Otras entidades a las que el evento refiere: la venta de un descuento, el empleado de una venta... */
    related: { entityType: string; entityId: number }[];
}

/** Condiciones combinables. `entityId` requiere `entityType`; `from` se incluye y `to` se excluye. */
export interface AuditEventFilter {
    userId: number | null;
    entityType: string | null;
    entityId: number | null;
    eventType: string | null;
    operationId: string | null;
    from: string | null;
    to: string | null;
}

@Injectable({ providedIn: 'root' })
export class AuditApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest, filter: AuditEventFilter): Observable<Page<AuditEvent>> {
        return this.api.getPage<AuditEvent>('/audit-events', request, { ...filter });
    }

    /** Eventos, del más reciente al más antiguo, que refieren a la entidad desde sus valores o metadatos. */
    referencing(entityType: string, entityId: number, request: PageRequest): Observable<Page<AuditEvent>> {
        return this.api.getPage<AuditEvent>('/audit-events', request, { referencesType: entityType, referencesId: entityId });
    }

    get(id: string): Observable<AuditEvent> {
        return this.api.get<AuditEvent>(`/audit-events/${encodeURIComponent(id)}`);
    }
}
