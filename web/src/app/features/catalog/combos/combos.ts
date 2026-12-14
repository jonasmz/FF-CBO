import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { Confirm } from '@/app/shared/confirm/confirm';
import { MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateChange } from '@/app/shared/state-change/state-change';
import { ComboDialog } from './combo-dialog';
import { Combo, CombosApi } from './combos-api';

@Component({
    selector: 'app-combos',
    imports: [ButtonModule, TagModule, PagedTable, MoneyPipe, QuantityPipe, ComboDialog],
    providers: [StateChange],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Combos</h1>
                <p-button label="Nuevo combo" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-paged-table [source]="source" emptyMessage="No hay combos.">
                <ng-template #columns>
                    <tr>
                        <th>Nombre</th>
                        <th>Productos</th>
                        <th class="text-right!">Lista</th>
                        <th class="text-right!">Descuento</th>
                        <th class="text-right!">Precio final</th>
                        <th>Estado</th>
                        <th class="text-right!">Acciones</th>
                    </tr>
                </ng-template>
                <ng-template #row let-combo>
                    <tr>
                        <td [class.text-muted-color]="!combo.isActive">{{ combo.name }}</td>
                        <td [class.text-muted-color]="!combo.isActive">
                            @for (item of combo.items; track item.menuItemId) {
                                <span class="block">{{ item.quantity | quantity }} × {{ item.name }}</span>
                            }
                        </td>
                        <td class="text-right! whitespace-nowrap" [class.text-muted-color]="!combo.isActive">{{ combo.listPrice | money }}</td>
                        <td class="text-right! whitespace-nowrap" [class.text-muted-color]="!combo.isActive">
                            {{ combo.discountAmount | money }}
                            @if (combo.discountType === 'PERCENTAGE') {
                                <small class="block text-muted-color">{{ combo.discountValue | quantity: 2 }} %</small>
                            }
                        </td>
                        <td class="text-right! whitespace-nowrap font-semibold" [class.text-muted-color]="!combo.isActive">{{ combo.finalPrice | money }}</td>
                        <td>
                            <p-tag [value]="combo.isActive ? 'Activo' : 'Inactivo'" [severity]="combo.isActive ? 'success' : 'secondary'" />
                            @if (combo.isActive && !combo.isOffered) {
                                <p-tag value="No se ofrece" severity="warn" styleClass="mt-1 whitespace-nowrap" />
                                <small class="block mt-1 text-muted-color">Tiene un producto sin ofrecer.</small>
                            }
                        </td>
                        <td>
                            <div class="flex justify-end gap-1">
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar ' + combo.name" title="Editar" [disabled]="state.changing()" (onClick)="open(combo)" />
                                @if (combo.isActive) {
                                    <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar ' + combo.name" title="Desactivar" [disabled]="state.changing()" (onClick)="deactivate(combo)" />
                                } @else {
                                    <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true" [ariaLabel]="'Activar ' + combo.name" title="Activar" [disabled]="state.changing()" (onClick)="setActive(combo, true)" />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (editing(); as dialog) {
            <app-combo-dialog [combo]="dialog.combo" (saved)="onSaved(dialog.combo, $event)" (outdated)="close(true)" (imageChanged)="imageDirty = true" (closed)="close(imageDirty)" />
        }`
})
export class Combos {
    private readonly combos = inject(CombosApi);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);
    protected readonly state = inject(StateChange);

    private readonly table = viewChild.required(PagedTable);

    protected readonly source = (request: PageRequest) => this.combos.list(request);

    /** `null` con el diálogo cerrado; `combo: null` para un alta. */
    protected readonly editing = signal<{ combo: Combo | null } | null>(null);

    /** Se guardó una imagen con el diálogo abierto. */
    protected imageDirty = false;

    protected open(combo: Combo | null): void {
        this.imageDirty = false;
        this.editing.set({ combo });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);

        if (reload) {
            this.table().reload();
        }
    }

    protected onSaved(previous: Combo | null, combo: Combo): void {
        this.notifier.success(previous ? 'Combo guardado' : 'Combo creado', combo.name);
        this.close(true);
    }

    protected async deactivate(combo: Combo): Promise<void> {
        const accepted = await this.confirm.ask({
            header: 'Desactivar combo',
            message: `«${combo.name}» no podrá agregarse a más ventas. Las que ya lo tienen lo conservan. ¿Desactivar este combo?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(combo, false);
        }
    }

    protected setActive(combo: Combo, isActive: boolean): void {
        const { id, name, description, discountType, discountValue, version } = combo;
        const items = combo.items.map(({ menuItemId, quantity }) => ({ menuItemId, quantity }));

        this.state.apply(this.combos.update(id, { name, description, discountType, discountValue, items, isActive, version }), { summary: isActive ? 'Combo activado' : 'Combo desactivado', detail: name }, () => this.table().reload());
    }
}
