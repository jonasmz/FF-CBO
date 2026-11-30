import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { Confirm } from '@/app/shared/confirm/confirm';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateChange } from '@/app/shared/state-change/state-change';
import { PaymentMethodDialog } from './payment-method-dialog';
import { PaymentMethod, PaymentMethodsApi } from './payment-methods-api';

@Component({
    selector: 'app-payment-methods',
    imports: [ButtonModule, TagModule, PagedTable, PaymentMethodDialog],
    providers: [StateChange],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Medios de pago</h1>
                <p-button label="Nuevo medio de pago" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-paged-table [source]="source" emptyMessage="No hay medios de pago.">
                <ng-template #columns>
                    <tr>
                        <th>Nombre</th>
                        <th>Código</th>
                        <th>Afecta el efectivo</th>
                        <th>Estado</th>
                        <th class="text-right!">Acciones</th>
                    </tr>
                </ng-template>
                <ng-template #row let-method>
                    <tr>
                        <td [class.text-muted-color]="!method.isActive">{{ method.name }}</td>
                        <td [class.text-muted-color]="!method.isActive">{{ method.code }}</td>
                        <td [class.text-muted-color]="!method.isActive">{{ method.affectsCashBalance ? 'Sí' : 'No' }}</td>
                        <td>
                            <p-tag [value]="method.isActive ? 'Activo' : 'Inactivo'" [severity]="method.isActive ? 'success' : 'secondary'" />
                        </td>
                        <td>
                            <div class="flex justify-end gap-1">
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar ' + method.name" title="Editar" [disabled]="state.changing()" (onClick)="open(method)" />
                                @if (method.isActive) {
                                    <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar ' + method.name" title="Desactivar" [disabled]="state.changing()" (onClick)="deactivate(method)" />
                                } @else {
                                    <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true" [ariaLabel]="'Activar ' + method.name" title="Activar" [disabled]="state.changing()" (onClick)="setActive(method, true)" />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (editing(); as dialog) {
            <app-payment-method-dialog [method]="dialog.method" (saved)="onSaved(dialog.method, $event)" (outdated)="close(true)" (closed)="close(false)" />
        }`
})
export class PaymentMethods {
    private readonly paymentMethods = inject(PaymentMethodsApi);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);
    protected readonly state = inject(StateChange);

    private readonly table = viewChild.required(PagedTable);

    protected readonly source = (request: PageRequest) => this.paymentMethods.list(request);

    /** `null` con el diálogo cerrado; `method: null` para un alta. */
    protected readonly editing = signal<{ method: PaymentMethod | null } | null>(null);

    protected open(method: PaymentMethod | null): void {
        this.editing.set({ method });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);

        if (reload) {
            this.table().reload();
        }
    }

    protected onSaved(previous: PaymentMethod | null, method: PaymentMethod): void {
        this.notifier.success(previous ? 'Medio de pago guardado' : 'Medio de pago creado', method.name);
        this.close(true);
    }

    protected async deactivate(method: PaymentMethod): Promise<void> {
        const accepted = await this.confirm.ask({
            header: 'Desactivar medio de pago',
            message: `«${method.name}» no podrá usarse en operaciones nuevas. ¿Desactivar este medio de pago?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(method, false);
        }
    }

    protected setActive(method: PaymentMethod, isActive: boolean): void {
        const { id, code, name, affectsCashBalance, version } = method;

        this.state.apply(this.paymentMethods.update(id, { code, name, affectsCashBalance, isActive, version }), { summary: isActive ? 'Medio de pago activado' : 'Medio de pago desactivado', detail: name }, () => this.table().reload());
    }
}
