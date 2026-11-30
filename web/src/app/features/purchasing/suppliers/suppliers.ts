import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { Confirm } from '@/app/shared/confirm/confirm';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateChange } from '@/app/shared/state-change/state-change';
import { SupplierDialog } from './supplier-dialog';
import { Supplier, SuppliersApi } from './suppliers-api';

@Component({
    selector: 'app-suppliers',
    imports: [ButtonModule, TagModule, PagedTable, SupplierDialog],
    providers: [StateChange],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Proveedores</h1>
                <p-button label="Nuevo proveedor" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-paged-table [source]="source" emptyMessage="No hay proveedores.">
                <ng-template #columns>
                    <tr>
                        <th>Nombre y dirección</th>
                        <th>Contacto</th>
                        <th>Estado</th>
                        <th class="text-right!">Acciones</th>
                    </tr>
                </ng-template>
                <ng-template #row let-supplier>
                    <tr>
                        <td class="break-words" [class.text-muted-color]="!supplier.isActive">
                            <div>{{ supplier.name }}</div>
                            @if (supplier.address) {
                                <div class="text-sm text-muted-color">{{ supplier.address }}</div>
                            }
                        </td>
                        <td class="break-words" [class.text-muted-color]="!supplier.isActive">
                            @if (supplier.contactName) {
                                <div>{{ supplier.contactName }}</div>
                            }
                            @if (supplier.phone) {
                                <div>{{ supplier.phone }}</div>
                            }
                            @if (supplier.email) {
                                <div class="break-all">{{ supplier.email }}</div>
                            }
                            @if (!supplier.contactName && !supplier.phone && !supplier.email) {
                                —
                            }
                        </td>
                        <td>
                            <p-tag [value]="supplier.isActive ? 'Activo' : 'Inactivo'" [severity]="supplier.isActive ? 'success' : 'secondary'" />
                        </td>
                        <td>
                            <div class="flex justify-end gap-1">
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar a ' + supplier.name" title="Editar" [disabled]="state.changing()" (onClick)="open(supplier)" />
                                @if (supplier.isActive) {
                                    <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar a ' + supplier.name" title="Desactivar" [disabled]="state.changing()" (onClick)="deactivate(supplier)" />
                                } @else {
                                    <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true" [ariaLabel]="'Activar a ' + supplier.name" title="Activar" [disabled]="state.changing()" (onClick)="setActive(supplier, true)" />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (editing(); as dialog) {
            <app-supplier-dialog [supplier]="dialog.supplier" (saved)="onSaved(dialog.supplier, $event)" (outdated)="close(true)" (closed)="close(false)" />
        }`
})
export class Suppliers {
    private readonly suppliers = inject(SuppliersApi);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);
    protected readonly state = inject(StateChange);

    private readonly list = viewChild.required(PagedTable);

    protected readonly source = (request: PageRequest) => this.suppliers.list(request);

    /** `null` con el diálogo cerrado; `supplier: null` para un alta. */
    protected readonly editing = signal<{ supplier: Supplier | null } | null>(null);

    protected open(supplier: Supplier | null): void {
        this.editing.set({ supplier });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);

        if (reload) {
            this.list().reload();
        }
    }

    protected onSaved(previous: Supplier | null, supplier: Supplier): void {
        this.notifier.success(previous ? 'Proveedor guardado' : 'Proveedor creado', supplier.name);
        this.close(true);
    }

    protected async deactivate(supplier: Supplier): Promise<void> {
        const accepted = await this.confirm.ask({
            header: 'Desactivar proveedor',
            message: `No se podrán pedir órdenes a nombre de ${supplier.name}. ¿Desactivar este proveedor?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(supplier, false);
        }
    }

    protected setActive(supplier: Supplier, isActive: boolean): void {
        const { name, contactName, phone, email, address, version } = supplier;

        this.state.apply(this.suppliers.update(supplier.id, { name, contactName, phone, email, address, isActive, version }), { summary: isActive ? 'Proveedor activado' : 'Proveedor desactivado', detail: name }, () => this.list().reload());
    }
}
