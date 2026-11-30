import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { Confirm } from '@/app/shared/confirm/confirm';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { StateChange } from '@/app/shared/state-change/state-change';
import { CategoriesApi, Category } from './categories-api';
import { CategoryDialog } from './category-dialog';

@Component({
    selector: 'app-categories',
    imports: [ButtonModule, TagModule, PagedTable, CategoryDialog],
    providers: [StateChange],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Categorías</h1>
                <p-button label="Nueva categoría" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-paged-table [source]="source" emptyMessage="No hay categorías.">
                <ng-template #columns>
                    <tr>
                        <th>Nombre</th>
                        <th>Descripción</th>
                        <th>Estado</th>
                        <th class="text-right!">Acciones</th>
                    </tr>
                </ng-template>
                <ng-template #row let-category>
                    <tr>
                        <td [class.text-muted-color]="!category.isActive">{{ category.name }}</td>
                        <td [class.text-muted-color]="!category.isActive">{{ category.description ?? '—' }}</td>
                        <td>
                            <p-tag [value]="category.isActive ? 'Activa' : 'Inactiva'" [severity]="category.isActive ? 'success' : 'secondary'" />
                        </td>
                        <td>
                            <div class="flex justify-end gap-1">
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar ' + category.name" title="Editar" [disabled]="state.changing()" (onClick)="open(category)" />
                                @if (category.isActive) {
                                    <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar ' + category.name" title="Desactivar" [disabled]="state.changing()" (onClick)="deactivate(category)" />
                                } @else {
                                    <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true" [ariaLabel]="'Activar ' + category.name" title="Activar" [disabled]="state.changing()" (onClick)="setActive(category, true)" />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (editing(); as dialog) {
            <app-category-dialog [category]="dialog.category" (saved)="onSaved(dialog.category, $event)" (outdated)="close(true)" (closed)="close(false)" />
        }`
})
export class Categories {
    private readonly categories = inject(CategoriesApi);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);
    protected readonly state = inject(StateChange);

    private readonly table = viewChild.required(PagedTable);

    protected readonly source = (request: PageRequest) => this.categories.list(request);

    /** `null` con el diálogo cerrado; `category: null` para un alta. */
    protected readonly editing = signal<{ category: Category | null } | null>(null);

    protected open(category: Category | null): void {
        this.editing.set({ category });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);

        if (reload) {
            this.table().reload();
        }
    }

    protected onSaved(previous: Category | null, category: Category): void {
        this.notifier.success(previous ? 'Categoría guardada' : 'Categoría creada', category.name);
        this.close(true);
    }

    protected async deactivate(category: Category): Promise<void> {
        const accepted = await this.confirm.ask({
            header: 'Desactivar categoría',
            message: `Los productos de «${category.name}» dejarán de ofrecerse y no se podrán cargar productos nuevos en ella. ¿Desactivar esta categoría?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(category, false);
        }
    }

    protected setActive(category: Category, isActive: boolean): void {
        this.state.apply(
            this.categories.update(category.id, { name: category.name, description: category.description, isActive, version: category.version }),
            { summary: isActive ? 'Categoría activada' : 'Categoría desactivada', detail: category.name },
            () => this.table().reload()
        );
    }
}
