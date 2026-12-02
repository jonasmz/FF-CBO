import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { SelectModule } from '@openng/optimus-ui/select';
import { PageRequest } from '@/app/core/api/page';
import { AppSettings } from '@/app/core/settings/app-settings';
import { UsersApi } from '@/app/features/identity/users/users-api';
import { startOfDayIn } from '@/app/shared/format/format';
import { DateTimePipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { FilterReset } from '@/app/shared/saved-filters/filter-reset';
import { FILTER_VIEWS, clearedFilters, keepFilters } from '@/app/shared/saved-filters/saved-filters';
import { StateView } from '@/app/shared/state-view/state-view';
import { AuditApi, AuditEvent, AuditEventFilter } from '../audit-api';
import { ENTITY_TYPES, EVENT_TYPES, actorName, entityName, labelOf } from '../audit-labels';

/** Solo años de cuatro cifras desde 2000: los anteriores aparecen mientras se escribe el año. */
const DATE = /^2\d{3}-\d{2}-\d{2}$/;

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const ID = /^[1-9]\d{0,14}$/;

/** Las opciones conocidas y la de la URL aunque no esté entre ellas. */
function options(labels: Record<string, string>, selected: string | null) {
    const types = Object.keys(labels);

    if (selected !== null && !types.includes(selected)) {
        types.push(selected);
    }

    return types.map((value) => ({ value, label: labelOf(labels, value) }));
}

/** Eventos del más reciente al más antiguo, con filtros en la URL (RU-08-01). */
@Component({
    selector: 'app-audit-list',
    imports: [ReactiveFormsModule, RouterLink, ButtonModule, InputTextModule, SelectModule, DateTimePipe, PagedTable, StateView, FilterReset],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
        <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
            <h1 class="text-2xl! m-0!">Auditoría</h1>
            <app-filter-reset [active]="hasFilters()" (reset)="resetFilters()" />
        </div>

        <app-state-view [loading]="!users.hasValue()" [error]="users.error()" (retry)="users.reload()">
            <form [formGroup]="filters" class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 xl:grid-cols-4 gap-4 mb-4" role="search" (submit)="$event.preventDefault()">
                <div>
                    <label for="auditUser" class="block font-medium mb-2">Usuario</label>
                    <p-select inputId="auditUser" formControlName="userId" [options]="userOptions()" placeholder="Todos" [showClear]="true" [filter]="true" filterBy="label" styleClass="w-full min-h-[44px] items-center" />
                </div>
                <div>
                    <label for="auditEventType" class="block font-medium mb-2">Tipo</label>
                    <p-select inputId="auditEventType" formControlName="eventType" [options]="eventOptions()" placeholder="Todos" [showClear]="true" [filter]="true" filterBy="label,value" styleClass="w-full min-h-[44px] items-center">
                        <ng-template #item let-option>
                            <div>
                                {{ option.label }}
                                <small class="block text-muted-color">{{ option.value }}</small>
                            </div>
                        </ng-template>
                    </p-select>
                </div>
                <div>
                    <label for="auditEntityType" class="block font-medium mb-2">Entidad</label>
                    <p-select inputId="auditEntityType" formControlName="entityType" [options]="entityOptions()" placeholder="Todas" [showClear]="true" [filter]="true" filterBy="label,value" styleClass="w-full min-h-[44px] items-center" />
                </div>
                <div>
                    <label for="auditEntityId" class="block font-medium mb-2">Número de entidad</label>
                    <input pInputText id="auditEntityId" inputmode="numeric" autocomplete="off" formControlName="entityId" class="w-full min-h-[44px]" aria-describedby="auditEntityIdHelp" />
                    <small id="auditEntityIdHelp" class="block mt-1 text-muted-color">Requiere elegir la entidad.</small>
                </div>
                <div class="sm:col-span-2 md:col-span-1 xl:col-span-2">
                    <label for="auditOperation" class="block font-medium mb-2">Operación</label>
                    <input pInputText id="auditOperation" autocomplete="off" spellcheck="false" formControlName="operationId" class="w-full min-h-[44px]" placeholder="Identificador completo" />
                </div>
                <div>
                    <label for="auditFrom" class="block font-medium mb-2">Desde</label>
                    <input pInputText type="date" id="auditFrom" formControlName="from" class="w-full min-h-[44px]" />
                </div>
                <div>
                    <label for="auditTo" class="block font-medium mb-2">Hasta</label>
                    <input pInputText type="date" id="auditTo" formControlName="to" class="w-full min-h-[44px]" />
                </div>
            </form>

            <app-paged-table [source]="source()" emptyMessage="No hay eventos para mostrar.">
                <ng-template #columns>
                    <tr>
                        <th>Fecha</th>
                        <th>Evento</th>
                        <th>Entidad</th>
                        <th class="hidden! lg:table-cell!">Usuario</th>
                        <th class="text-right!">Detalle</th>
                    </tr>
                </ng-template>
                <ng-template #row let-event>
                    <tr>
                        <td>{{ event.occurredAt | dateTime }}</td>
                        <td>
                            {{ eventName(event) }}
                            <small class="block mt-1 text-muted-color break-all">{{ event.eventType }}</small>
                            <small class="block mt-1 text-muted-color break-all lg:hidden">{{ actor(event) }}</small>
                        </td>
                        <td>{{ entity(event) }}</td>
                        <td class="hidden! lg:table-cell! break-all">{{ actor(event) }}</td>
                        <td>
                            <div class="flex justify-end">
                                <p-button [attr.tabindex]="-1" icon="pi pi-eye" [text]="true" [rounded]="true" styleClass="min-h-[44px] min-w-[44px]" [ariaLabel]="'Ver el evento ' + event.id" title="Ver detalle" [routerLink]="['/audit', event.id]" />
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </app-state-view>
    </div>`
})
export class AuditList {
    private readonly api = inject(AuditApi);
    private readonly usersApi = inject(UsersApi);
    private readonly settings = inject(AppSettings);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);

    protected readonly users = rxResource({ stream: () => this.usersApi.all() });

    private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });

    /** Los filtros como viven en la URL; las fechas son `yyyy-MM-dd`, ambas inclusive. */
    private readonly filter = computed(() => readFilter(this.params()), { equal: sameFilter });

    protected readonly userOptions = computed(() => {
        const users = this.users.hasValue() ? this.users.value() : [];
        const entries = users.map((user) => ({ value: user.id, label: user.email }));
        const selected = this.filter().userId;

        if (selected !== null && !users.some((user) => user.id === selected)) {
            entries.push({ value: selected, label: `Usuario #${selected}` });
        }

        return entries;
    });

    protected readonly eventOptions = computed(() => options(EVENT_TYPES, this.filter().eventType));

    protected readonly entityOptions = computed(() => options(ENTITY_TYPES, this.filter().entityType));

    /** Los días son los de la zona del restaurante (RU-G-13). */
    protected readonly source = computed(() => {
        const { from, to, ...rest } = this.filter();
        const timeZone = this.settings.timeZone();
        const filter: AuditEventFilter = {
            ...rest,
            from: from && startOfDayIn(timeZone, from),
            to: to && startOfDayIn(timeZone, to, 1)
        };

        return (request: PageRequest) => this.api.list(request, filter);
    });

    protected readonly hasFilters = computed(() => Object.values(this.filter()).some((value) => value !== null));

    protected readonly filters = new FormGroup({
        userId: new FormControl<number | null>(null),
        eventType: new FormControl<string | null>(null),
        entityType: new FormControl<string | null>(null),
        entityId: new FormControl('', { nonNullable: true }),
        operationId: new FormControl('', { nonNullable: true }),
        from: new FormControl('', { nonNullable: true }),
        to: new FormControl('', { nonNullable: true })
    });

    constructor() {
        const { userId, eventType, entityType, entityId, operationId, from, to } = this.filters.controls;

        keepFilters('audit');

        // También al volver atrás en el navegador o al elegir de nuevo la sección en el menú.
        this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
            const filter = readFilter(params);

            userId.setValue(filter.userId, { emitEvent: false });
            eventType.setValue(filter.eventType, { emitEvent: false });
            entityType.setValue(filter.entityType, { emitEvent: false });

            if (filter.entityType === null) {
                entityId.disable({ emitEvent: false });
            } else {
                entityId.enable({ emitEvent: false });
            }

            // Sin reescribir lo igual, que movería el cursor mientras se escribe.
            for (const [control, text] of [
                [entityId, filter.entityId === null ? '' : String(filter.entityId)],
                [operationId, filter.operationId ?? ''],
                [from, filter.from ?? ''],
                [to, filter.to ?? '']
            ] as const) {
                if (control.value.trim() !== text) {
                    control.setValue(text, { emitEvent: false });
                }
            }
        });

        this.filters.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.applyFilters());
    }

    protected eventName(event: AuditEvent): string {
        return labelOf(EVENT_TYPES, event.eventType);
    }

    protected entity(event: AuditEvent): string {
        return entityName(event);
    }

    protected actor(event: AuditEvent): string {
        return actorName(this.users.hasValue() ? this.users.value() : [], event);
    }

    protected resetFilters(): void {
        this.router.navigate([], { relativeTo: this.route, queryParams: clearedFilters(FILTER_VIEWS.audit), replaceUrl: true });
    }

    private applyFilters(): void {
        const { userId, eventType, entityType, entityId, operationId, from, to } = this.filters.getRawValue();
        const id = entityId.trim();
        const operation = operationId.trim();

        // Un valor a medio escribir espera a estar completo.
        if ((id !== '' && !ID.test(id)) || (operation !== '' && !UUID.test(operation)) || [from, to].some((date) => date !== '' && !DATE.test(date))) {
            return;
        }

        this.router.navigate([], {
            relativeTo: this.route,
            queryParams: { userId, eventType, entityType, entityId: (entityType && id) || null, operationId: operation || null, from: from || null, to: to || null },
            replaceUrl: true
        });
    }
}

/** Ignora los valores de la URL que no sirven como filtro. */
function readFilter(params: ParamMap): AuditEventFilter {
    const text = (name: string, format?: RegExp) => {
        const value = params.get(name);

        return value && (!format || format.test(value)) ? value : null;
    };
    const id = (name: string) => {
        const value = text(name, ID);

        return value === null ? null : Number(value);
    };
    const entityType = text('entityType');

    return {
        userId: id('userId'),
        eventType: text('eventType'),
        entityType,
        entityId: entityType === null ? null : id('entityId'),
        operationId: text('operationId', UUID),
        from: text('from', DATE),
        to: text('to', DATE)
    };
}

function sameFilter(a: AuditEventFilter, b: AuditEventFilter): boolean {
    return (Object.keys(a) as (keyof AuditEventFilter)[]).every((key) => a[key] === b[key]);
}
