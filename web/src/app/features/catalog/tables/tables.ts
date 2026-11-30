import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { Confirm } from '@/app/shared/confirm/confirm';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateChange } from '@/app/shared/state-change/state-change';
import { TableDialog } from './table-dialog';
import { DiningTable, TablesApi } from './tables-api';

@Component({
    selector: 'app-tables',
    imports: [ButtonModule, TagModule, PagedTable, TableDialog],
    providers: [StateChange],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Mesas</h1>
                <p-button label="Nueva mesa" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-paged-table [source]="source" emptyMessage="No hay mesas.">
                <ng-template #columns>
                    <tr>
                        <th>Número</th>
                        <th>Nombre</th>
                        <th>Capacidad</th>
                        <th>Estado</th>
                        <th class="text-right!">Acciones</th>
                    </tr>
                </ng-template>
                <ng-template #row let-table>
                    <tr>
                        <td [class.text-muted-color]="!table.isActive">{{ table.tableNumber }}</td>
                        <td [class.text-muted-color]="!table.isActive">{{ table.name ?? '—' }}</td>
                        <td [class.text-muted-color]="!table.isActive">{{ table.capacity }}</td>
                        <td>
                            <p-tag [value]="table.isActive ? 'Activa' : 'Inactiva'" [severity]="table.isActive ? 'success' : 'secondary'" />
                        </td>
                        <td>
                            <div class="flex justify-end gap-1">
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar la mesa ' + table.tableNumber" title="Editar" [disabled]="state.changing()" (onClick)="open(table)" />
                                @if (table.isActive) {
                                    <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar la mesa ' + table.tableNumber" title="Desactivar" [disabled]="state.changing()" (onClick)="deactivate(table)" />
                                } @else {
                                    <p-button
                                        icon="pi pi-check"
                                        severity="success"
                                        [text]="true"
                                        [rounded]="true"
                                        [ariaLabel]="'Activar la mesa ' + table.tableNumber"
                                        title="Activar"
                                        [disabled]="state.changing()"
                                        (onClick)="setActive(table, true)"
                                    />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (editing(); as dialog) {
            <app-table-dialog [table]="dialog.table" (saved)="onSaved(dialog.table, $event)" (outdated)="close(true)" (closed)="close(false)" />
        }`
})
export class Tables {
    private readonly tables = inject(TablesApi);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);
    protected readonly state = inject(StateChange);

    private readonly list = viewChild.required(PagedTable);

    protected readonly source = (request: PageRequest) => this.tables.list(request);

    /** `null` con el diálogo cerrado; `table: null` para un alta. */
    protected readonly editing = signal<{ table: DiningTable | null } | null>(null);

    protected open(table: DiningTable | null): void {
        this.editing.set({ table });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);

        if (reload) {
            this.list().reload();
        }
    }

    protected onSaved(previous: DiningTable | null, table: DiningTable): void {
        this.notifier.success(previous ? 'Mesa guardada' : 'Mesa creada', `Mesa ${table.tableNumber}`);
        this.close(true);
    }

    protected async deactivate(table: DiningTable): Promise<void> {
        const accepted = await this.confirm.ask({
            header: 'Desactivar mesa',
            message: `La mesa ${table.tableNumber} no podrá usarse en ventas nuevas. ¿Desactivar esta mesa?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(table, false);
        }
    }

    protected setActive(table: DiningTable, isActive: boolean): void {
        this.state.apply(
            this.tables.update(table.id, { tableNumber: table.tableNumber, name: table.name, capacity: table.capacity, isActive, version: table.version }),
            { summary: isActive ? 'Mesa activada' : 'Mesa desactivada', detail: `Mesa ${table.tableNumber}` },
            () => this.list().reload()
        );
    }
}
