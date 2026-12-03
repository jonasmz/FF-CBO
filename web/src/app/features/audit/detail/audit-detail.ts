import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { Observable, forkJoin, map, of, switchMap } from 'rxjs';
import { Page } from '@/app/core/api/page';
import { UsersApi } from '@/app/features/identity/users/users-api';
import { DateTimePipe } from '@/app/shared/format/format.pipes';
import { StateView } from '@/app/shared/state-view/state-view';
import { AuditApi, AuditEvent } from '../audit-api';
import { EVENT_TYPES, actorName, entityName, labelOf } from '../audit-labels';

const REFERENCING_LIMIT = 20;

interface Comparison {
    name: string;
    before: string;
    after: string;
    changed: boolean;
}

/** Las propiedades de un objeto JSON; cualquier otra cosa no tiene. */
function entries(value: unknown): Record<string, unknown> {
    return value !== null && typeof value === 'object' && !Array.isArray(value) ? (value as Record<string, unknown>) : {};
}

/** El valor como texto, tal como llega: sin interpretarlo (RU-08-03). */
function asText(values: Record<string, unknown>, name: string): string {
    if (!Object.hasOwn(values, name)) {
        return '—';
    }

    const value = values[name];

    return typeof value === 'string' ? value : JSON.stringify(value, null, 2);
}

/** Un evento: quién y cuándo, valores anteriores y nuevos, y metadatos (RU-08-02). */
@Component({
    selector: 'app-audit-detail',
    imports: [RouterLink, ButtonModule, DateTimePipe, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="max-w-5xl">
        <app-state-view [loading]="resource.isLoading()" [error]="resource.error()" (retry)="resource.reload()">
            @if (view(); as view) {
                <section class="card" aria-labelledby="eventTitle">
                    <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                        <div>
                            <h1 id="eventTitle" class="text-2xl! m-0!">{{ view.title }}</h1>
                            <small class="block mt-1 text-muted-color break-all">{{ view.event.eventType }} · evento #{{ view.event.id }}</small>
                        </div>
                        <p-button [attr.tabindex]="-1" label="Auditoría" icon="pi pi-arrow-left" severity="secondary" [outlined]="true" styleClass="min-h-[44px]" routerLink="/audit" />
                    </div>

                    <dl class="grid grid-cols-1 md:grid-cols-2 gap-4 m-0">
                        <div>
                            <dt class="font-medium">Fecha</dt>
                            <dd class="m-0">{{ view.event.occurredAt | dateTime }}</dd>
                        </div>
                        <div>
                            <dt class="font-medium">Usuario</dt>
                            <dd class="m-0 break-all">{{ view.actor }}</dd>
                        </div>
                        <div>
                            <dt class="font-medium">Entidad</dt>
                            <dd class="m-0">{{ view.entity }}</dd>
                        </div>
                        <div>
                            <dt class="font-medium">Operación</dt>
                            <dd class="m-0 break-all">{{ view.event.operationId ?? '—' }}</dd>
                        </div>
                        <div>
                            <dt class="font-medium">Dirección IP</dt>
                            <dd class="m-0 break-all">{{ view.event.ipAddress ?? '—' }}</dd>
                        </div>
                        <div>
                            <dt class="font-medium">Navegador o cliente</dt>
                            <dd class="m-0 break-all">{{ view.event.userAgent ?? '—' }}</dd>
                        </div>
                    </dl>

                    <div class="flex flex-wrap gap-3 mt-6">
                        @if (view.event.operationId; as operationId) {
                            <p-button [attr.tabindex]="-1" label="Eventos de esta operación" icon="pi pi-filter" [outlined]="true" styleClass="min-h-[44px]" routerLink="/audit" [queryParams]="{ operationId }" />
                        }
                        @if (view.event.entityId !== null) {
                            <p-button
                                [attr.tabindex]="-1"
                                label="Eventos de esta entidad"
                                icon="pi pi-filter"
                                [outlined]="true"
                                styleClass="min-h-[44px]"
                                routerLink="/audit"
                                [queryParams]="{ entityType: view.event.entityType, entityId: view.event.entityId }"
                            />
                        }
                    </div>
                </section>

                <section class="card" aria-labelledby="relatedTitle">
                    <h2 id="relatedTitle" class="text-xl!">Relacionado</h2>

                    <h3 class="text-base! mt-0">Este evento refiere a</h3>
                    @if (view.related.length) {
                        <ul class="m-0 pl-5">
                            @for (item of view.related; track item.key) {
                                <li class="mb-1">
                                    <a routerLink="/audit" [queryParams]="{ entityType: item.entityType, entityId: item.entityId }">{{ item.name }}</a>
                                </li>
                            }
                        </ul>
                    } @else {
                        <p class="m-0 text-muted-color">No refiere a otras entidades.</p>
                    }

                    @if (view.event.entityId !== null) {
                        <h3 class="text-base! mt-6">Eventos que refieren a {{ view.entity }}</h3>
                        @if (view.referencing.length) {
                            <ul class="m-0 pl-5">
                                @for (item of view.referencing; track item.id) {
                                    <li class="mb-1">
                                        <a [routerLink]="['/audit', item.id]">{{ item.title }}</a>
                                        <small class="text-muted-color"> · {{ item.occurredAt | dateTime }} · {{ item.entity }}</small>
                                    </li>
                                }
                            </ul>
                            @if (view.moreReferencing) {
                                <small class="text-muted-color">Se muestran los {{ view.referencing.length }} más recientes.</small>
                            }
                        } @else {
                            <p class="m-0 text-muted-color">Ningún evento refiere a esta entidad.</p>
                        }
                    }
                </section>

                <section class="card" aria-labelledby="valuesTitle">
                    <h2 id="valuesTitle" class="text-xl!">Valores</h2>

                    @if (view.values.length) {
                        <div class="overflow-x-auto">
                            <table class="w-full border-collapse text-left">
                                <thead>
                                    <tr class="border-b border-surface">
                                        <th class="p-2">Campo</th>
                                        <th class="p-2">Anterior</th>
                                        <th class="p-2">Nuevo</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    @for (value of view.values; track value.name) {
                                        <tr class="border-b border-surface align-top" [class.bg-emphasis]="value.changed">
                                            <th scope="row" class="p-2 font-medium break-all">
                                                {{ value.name }}
                                                @if (value.changed) {
                                                    <small class="block font-normal text-muted-color">Cambió</small>
                                                }
                                            </th>
                                            <td class="p-2 whitespace-pre-wrap break-all">{{ value.before }}</td>
                                            <td class="p-2 whitespace-pre-wrap break-all">{{ value.after }}</td>
                                        </tr>
                                    }
                                </tbody>
                            </table>
                        </div>
                    } @else {
                        <p class="m-0 text-muted-color">El evento no registra valores.</p>
                    }
                </section>

                <section class="card" aria-labelledby="metadataTitle">
                    <h2 id="metadataTitle" class="text-xl!">Metadatos</h2>

                    @if (view.metadata.length) {
                        <dl class="grid grid-cols-1 md:grid-cols-2 gap-4 m-0">
                            @for (entry of view.metadata; track entry.name) {
                                <div>
                                    <dt class="font-medium break-all">{{ entry.name }}</dt>
                                    <dd class="m-0 whitespace-pre-wrap break-all">{{ entry.value }}</dd>
                                </div>
                            }
                        </dl>
                    } @else {
                        <p class="m-0 text-muted-color">El evento no tiene metadatos.</p>
                    }
                </section>
            }
        </app-state-view>
    </div>`
})
export class AuditDetail {
    private readonly api = inject(AuditApi);
    private readonly usersApi = inject(UsersApi);
    private readonly route = inject(ActivatedRoute);

    private readonly id = toSignal(this.route.paramMap.pipe(map((params) => params.get('id') ?? '')), { requireSync: true });

    protected readonly resource = rxResource({
        params: () => this.id(),
        stream: ({ params }) =>
            forkJoin({ event: this.api.get(params), users: this.usersApi.all() }).pipe(
                switchMap((loaded) => {
                    const { entityType, entityId } = loaded.event;
                    const referencing$: Observable<Page<AuditEvent> | null> = entityId === null ? of(null) : this.api.referencing(entityType, entityId, { page: 1, pageSize: REFERENCING_LIMIT });

                    return referencing$.pipe(map((referencing) => ({ ...loaded, referencing })));
                })
            )
    });

    protected readonly view = computed(() => {
        if (!this.resource.hasValue()) {
            return null;
        }

        const { event, users, referencing } = this.resource.value();
        const before = entries(event.oldValues);
        const after = entries(event.newValues);
        const metadata = entries(event.metadata);
        const values: Comparison[] = [...new Set([...Object.keys(before), ...Object.keys(after)])].map((name) => {
            const old = asText(before, name);
            const next = asText(after, name);

            // Solo se compara si hay ambos lados: un alta o una baja no son cambios.
            return { name, before: old, after: next, changed: event.oldValues !== null && event.newValues !== null && old !== next };
        });

        return {
            event,
            title: labelOf(EVENT_TYPES, event.eventType),
            actor: actorName(users, event),
            entity: entityName(event),
            values,
            related: event.related.map((item) => ({ ...item, key: `${item.entityType}:${item.entityId}`, name: entityName({ ...event, ...item }) })),
            // Un evento no se lista como referencia de sí mismo.
            referencing: (referencing?.items ?? []).filter((item) => item.id !== event.id).map((item) => ({ id: item.id, title: labelOf(EVENT_TYPES, item.eventType), occurredAt: item.occurredAt, entity: entityName(item) })),
            moreReferencing: (referencing?.total ?? 0) > REFERENCING_LIMIT,
            metadata: Object.keys(metadata).map((name) => ({ name, value: asText(metadata, name) }))
        };
    });
}
