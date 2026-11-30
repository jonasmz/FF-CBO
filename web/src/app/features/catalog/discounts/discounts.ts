import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { AppSettings } from '@/app/core/settings/app-settings';
import { Confirm } from '@/app/shared/confirm/confirm';
import { localDateIn } from '@/app/shared/format/format';
import { LocalDatePipe, MoneyPipe, QuantityPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateChange } from '@/app/shared/state-change/state-change';
import { DiscountDialog } from './discount-dialog';
import { Discount, DiscountsApi } from './discounts-api';

@Component({
    selector: 'app-discounts',
    imports: [ButtonModule, TagModule, PagedTable, LocalDatePipe, MoneyPipe, QuantityPipe, DiscountDialog],
    providers: [StateChange],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Descuentos</h1>
                <p-button label="Nuevo descuento" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-paged-table [source]="source" emptyMessage="No hay descuentos.">
                <ng-template #columns>
                    <tr>
                        <th>Nombre</th>
                        <th class="text-right!">Valor</th>
                        <th>Vigencia</th>
                        <th>Estado</th>
                        <th class="text-right!">Acciones</th>
                    </tr>
                </ng-template>
                <ng-template #row let-discount>
                    <tr>
                        <td [class.text-muted-color]="!discount.isActive">{{ discount.name }}</td>
                        <td class="text-right! whitespace-nowrap" [class.text-muted-color]="!discount.isActive">
                            @if (discount.discountType === 'PERCENTAGE') {
                                {{ discount.value | quantity: 2 }} %
                            } @else {
                                {{ discount.value | money }}
                            }
                        </td>
                        <td>
                            <p-tag [value]="isCurrent(discount) ? 'Vigente' : 'No vigente'" [severity]="isCurrent(discount) ? 'success' : 'warn'" styleClass="whitespace-nowrap" />
                            <small class="block mt-1 text-muted-color">
                                @if (discount.startDate && discount.endDate) {
                                    {{ discount.startDate | localDate }} a {{ discount.endDate | localDate }}
                                } @else if (discount.startDate) {
                                    Desde {{ discount.startDate | localDate }}
                                } @else if (discount.endDate) {
                                    Hasta {{ discount.endDate | localDate }}
                                } @else {
                                    Sin fechas límite
                                }
                            </small>
                        </td>
                        <td>
                            <p-tag [value]="discount.isActive ? 'Activo' : 'Inactivo'" [severity]="discount.isActive ? 'success' : 'secondary'" />
                        </td>
                        <td>
                            <div class="flex justify-end gap-1">
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar ' + discount.name" title="Editar" [disabled]="state.changing()" (onClick)="open(discount)" />
                                @if (discount.isActive) {
                                    <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar ' + discount.name" title="Desactivar" [disabled]="state.changing()" (onClick)="deactivate(discount)" />
                                } @else {
                                    <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true" [ariaLabel]="'Activar ' + discount.name" title="Activar" [disabled]="state.changing()" (onClick)="setActive(discount, true)" />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (editing(); as dialog) {
            <app-discount-dialog [discount]="dialog.discount" (saved)="onSaved(dialog.discount, $event)" (outdated)="close(true)" (closed)="close(false)" />
        }`
})
export class Discounts {
    private readonly discounts = inject(DiscountsApi);
    private readonly settings = inject(AppSettings);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);
    protected readonly state = inject(StateChange);

    private readonly table = viewChild.required(PagedTable);

    protected readonly source = (request: PageRequest) => this.discounts.list(request);

    /** `null` con el diálogo cerrado; `discount: null` para un alta. */
    protected readonly editing = signal<{ discount: Discount | null } | null>(null);

    /** Si las fechas incluyen hoy en la zona del restaurante (RU-03-05). El estado se muestra aparte. */
    protected isCurrent({ startDate, endDate }: Discount): boolean {
        const today = localDateIn(this.settings.timeZone(), new Date());

        return (!startDate || startDate <= today) && (!endDate || today <= endDate);
    }

    protected open(discount: Discount | null): void {
        this.editing.set({ discount });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);

        if (reload) {
            this.table().reload();
        }
    }

    protected onSaved(previous: Discount | null, discount: Discount): void {
        this.notifier.success(previous ? 'Descuento guardado' : 'Descuento creado', discount.name);
        this.close(true);
    }

    protected async deactivate(discount: Discount): Promise<void> {
        const accepted = await this.confirm.ask({
            header: 'Desactivar descuento',
            message: `«${discount.name}» no podrá aplicarse a más ventas. Las que ya lo tienen lo conservan. ¿Desactivar este descuento?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(discount, false);
        }
    }

    protected setActive(discount: Discount, isActive: boolean): void {
        const { id, name, discountType, value, startDate, endDate, version } = discount;

        this.state.apply(this.discounts.update(id, { name, discountType, value, startDate, endDate, isActive, version }), { summary: isActive ? 'Descuento activado' : 'Descuento desactivado', detail: name }, () => this.table().reload());
    }
}
