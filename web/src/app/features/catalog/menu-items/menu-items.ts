import { ChangeDetectionStrategy, Component, computed, inject, signal, viewChild } from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { SelectModule } from '@openng/optimus-ui/select';
import { TagModule } from '@openng/optimus-ui/tag';
import { debounceTime, merge } from 'rxjs';
import { PageRequest } from '@/app/core/api/page';
import { Notifier } from '@/app/core/notifications/notifier';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { FilterReset } from '@/app/shared/saved-filters/filter-reset';
import { FILTER_VIEWS, clearedFilters, keepFilters } from '@/app/shared/saved-filters/saved-filters';
import { StateView } from '@/app/shared/state-view/state-view';
import { CategoriesApi, Category } from '../categories/categories-api';
import { StateChange } from '@/app/shared/state-change/state-change';
import { MenuItemDialog } from './menu-item-dialog';
import { MenuItem, MenuItemFilter, MenuItemsApi } from './menu-items-api';

@Component({
    selector: 'app-menu-items',
    imports: [RouterLink, ReactiveFormsModule, ButtonModule, InputTextModule, SelectModule, TagModule, PagedTable, StateView, MoneyPipe, MenuItemDialog, FilterReset],
    providers: [StateChange],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Productos</h1>
                <div class="flex flex-wrap gap-2">
                    <app-filter-reset [active]="hasFilters()" (reset)="resetFilters()" />
                    <p-button label="Nuevo producto" icon="pi pi-plus" [disabled]="!categories.hasValue()" (onClick)="open(null)" />
                </div>
            </div>

            <app-state-view [loading]="!categories.hasValue()" [error]="categories.error()" (retry)="categories.reload()">
                <form [formGroup]="filters" class="grid grid-cols-1 md:grid-cols-3 gap-4 mb-4" role="search" (submit)="$event.preventDefault()">
                    <input pInputText type="search" formControlName="search" placeholder="Buscar por nombre o SKU" aria-label="Buscar por nombre o SKU" autocomplete="off" class="w-full" />
                    <p-select formControlName="categoryId" [options]="categoryOptions()" placeholder="Todas las categorías" ariaLabel="Categoría" [showClear]="true" styleClass="w-full" />
                    <p-select formControlName="isOffered" [options]="offeredOptions" placeholder="Ofrecidos y no ofrecidos" ariaLabel="Oferta" [showClear]="true" styleClass="w-full" />
                </form>

                <app-paged-table [source]="source()" emptyMessage="No hay productos para mostrar.">
                    <ng-template #columns>
                        <tr>
                            <th>Producto</th>
                            <th>Categoría</th>
                            <th class="text-right!">Precio</th>
                            <th>Disponibilidad</th>
                            <th>Oferta</th>
                            <th class="text-right!">Acciones</th>
                        </tr>
                    </ng-template>
                    <ng-template #row let-item>
                        <tr>
                            <td [class.text-muted-color]="!item.isOffered">
                                {{ item.name }}
                                @if (item.sku) {
                                    <small class="block mt-1 text-muted-color whitespace-nowrap">{{ item.sku }}</small>
                                }
                            </td>
                            <td [class.text-muted-color]="!item.isOffered">{{ categoryName(item) }}</td>
                            <td class="text-right! whitespace-nowrap" [class.text-muted-color]="!item.isOffered">{{ item.price | money }}</td>
                            <td>
                                <p-tag [value]="item.isAvailable ? 'Disponible' : 'No disponible'" [severity]="item.isAvailable ? 'success' : 'secondary'" />
                            </td>
                            <td>
                                <p-tag [value]="item.isOffered ? 'Ofrecido' : 'No ofrecido'" [severity]="item.isOffered ? 'success' : 'warn'" styleClass="whitespace-nowrap" />
                                @if (!item.isOffered) {
                                    <small class="block mt-1 text-muted-color">{{ notOfferedReason(item) }}</small>
                                }
                            </td>
                            <td>
                                <div class="flex justify-end gap-1">
                                    <p-button [attr.tabindex]="-1" icon="pi pi-list" [text]="true" [rounded]="true" [ariaLabel]="'Receta de ' + item.name" title="Receta" [routerLink]="['/inventory/recipes', item.id]" />
                                    <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar ' + item.name" title="Editar" [disabled]="state.changing()" (onClick)="open(item)" />
                                    @if (item.isAvailable) {
                                        <p-button
                                            icon="pi pi-ban"
                                            severity="danger"
                                            [text]="true"
                                            [rounded]="true"
                                            [ariaLabel]="'Marcar no disponible: ' + item.name"
                                            title="Marcar no disponible"
                                            [disabled]="state.changing()"
                                            (onClick)="setAvailability(item, false)"
                                        />
                                    } @else {
                                        <p-button
                                            icon="pi pi-check"
                                            severity="success"
                                            [text]="true"
                                            [rounded]="true"
                                            [ariaLabel]="'Marcar disponible: ' + item.name"
                                            title="Marcar disponible"
                                            [disabled]="state.changing()"
                                            (onClick)="setAvailability(item, true)"
                                        />
                                    }
                                </div>
                            </td>
                        </tr>
                    </ng-template>
                </app-paged-table>
            </app-state-view>
        </div>

        @if (editing(); as dialog) {
            <app-menu-item-dialog [item]="dialog.item" [categories]="categoryList()" (saved)="onSaved(dialog.item, $event)" (outdated)="close(true)" (imageChanged)="imageDirty = true" (closed)="close(imageDirty)" />
        }`
})
export class MenuItems {
    private readonly menuItems = inject(MenuItemsApi);
    private readonly categoriesApi = inject(CategoriesApi);
    private readonly notifier = inject(Notifier);
    private readonly router = inject(Router);
    private readonly route = inject(ActivatedRoute);
    protected readonly state = inject(StateChange);

    private readonly table = viewChild.required(PagedTable);

    protected readonly categories = rxResource({ stream: () => this.categoriesApi.all() });

    protected readonly categoryList = computed<Category[]>(() => (this.categories.hasValue() ? this.categories.value() : []));

    protected readonly categoryOptions = computed(() => this.categoryList().map((category) => ({ value: category.id, label: category.isActive ? category.name : `${category.name} (inactiva)` })));

    protected readonly offeredOptions = [
        { value: true, label: 'Ofrecidos' },
        { value: false, label: 'No ofrecidos' }
    ];

    private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });

    /** Los filtros viven en la URL (RU-03-04). */
    private readonly filter = computed(() => readFilter(this.params()), { equal: sameFilter });

    protected readonly source = computed(() => {
        const filter = this.filter();

        return (request: PageRequest) => this.menuItems.list(request, filter);
    });

    protected readonly hasFilters = computed(() => Object.values(this.filter()).some((value) => value !== null && value !== ''));

    protected readonly filters = new FormGroup({
        search: new FormControl('', { nonNullable: true }),
        categoryId: new FormControl<number | null>(null),
        isOffered: new FormControl<boolean | null>(null)
    });

    /** `null` con el diálogo cerrado; `item: null` para un alta. */
    protected readonly editing = signal<{ item: MenuItem | null } | null>(null);

    constructor() {
        const { search, categoryId, isOffered } = this.filters.controls;

        keepFilters('menuItems');

        // También al volver atrás en el navegador o al elegir de nuevo la sección en el menú.
        this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
            const filter = readFilter(params);

            // No pisa los espacios que se están escribiendo.
            if (search.value.trim() !== filter.search) {
                search.setValue(filter.search, { emitEvent: false });
            }

            categoryId.setValue(filter.categoryId, { emitEvent: false });
            isOffered.setValue(filter.isOffered, { emitEvent: false });
        });

        merge(search.valueChanges.pipe(debounceTime(300)), categoryId.valueChanges, isOffered.valueChanges)
            .pipe(takeUntilDestroyed())
            .subscribe(() => this.applyFilters());
    }

    protected categoryName(item: MenuItem): string {
        return this.categoryOf(item)?.name ?? '—';
    }

    /** Por qué no se ofrece (RU-03-02). */
    protected notOfferedReason(item: MenuItem): string {
        const reasons = [];

        if (!item.isAvailable) {
            reasons.push('Marcado no disponible');
        }

        if (this.categoryOf(item)?.isActive === false) {
            reasons.push('Categoría inactiva');
        }

        return reasons.join(' · ');
    }

    protected open(item: MenuItem | null): void {
        this.editing.set({ item });
    }

    protected imageDirty = false;

    protected close(reload: boolean): void {
        this.imageDirty = false;
        this.editing.set(null);

        if (reload) {
            this.reload();
        }
    }

    protected onSaved(previous: MenuItem | null, item: MenuItem): void {
        this.notifier.success(previous ? 'Producto guardado' : 'Producto creado', item.name);
        this.close(true);
    }

    protected setAvailability(item: MenuItem, isAvailable: boolean): void {
        this.state.apply(this.menuItems.setAvailability(item.id, isAvailable), { summary: isAvailable ? 'Producto disponible' : 'Producto no disponible', detail: item.name }, () => this.reload());
    }

    private categoryOf(item: MenuItem): Category | undefined {
        return this.categoryList().find((category) => category.id === item.categoryId);
    }

    /** Las categorías también pudieron cambiar: definen las opciones y el motivo. */
    private reload(): void {
        this.categories.reload();
        this.table().reload();
    }

    protected resetFilters(): void {
        this.router.navigate([], { relativeTo: this.route, queryParams: clearedFilters(FILTER_VIEWS.menuItems), replaceUrl: true });
    }

    private applyFilters(): void {
        const { search, categoryId, isOffered } = this.filters.getRawValue();

        this.router.navigate([], { relativeTo: this.route, queryParams: { search: search.trim() || null, categoryId, isOffered }, replaceUrl: true });
    }
}

function readFilter(params: ParamMap): MenuItemFilter {
    const categoryId = Number(params.get('categoryId'));
    const isOffered = params.get('isOffered');

    return {
        search: params.get('search')?.trim() ?? '',
        categoryId: Number.isSafeInteger(categoryId) && categoryId > 0 ? categoryId : null,
        isOffered: isOffered === 'true' ? true : isOffered === 'false' ? false : null
    };
}

function sameFilter(a: MenuItemFilter, b: MenuItemFilter): boolean {
    return a.search === b.search && a.categoryId === b.categoryId && a.isOffered === b.isOffered;
}
