import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { SelectModule } from '@openng/optimus-ui/select';
import { Observable } from 'rxjs';
import { FieldError } from '@/app/shared/field-error/field-error';
import { Category } from '../categories/categories-api';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { MenuItem, MenuItemsApi } from './menu-items-api';

@Component({
    selector: 'app-menu-item-dialog',
    imports: [ReactiveFormsModule, InputNumberModule, InputTextModule, SelectModule, FieldError, EntityDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="item() ? 'Editar producto' : 'Nuevo producto'"
        [submitLabel]="item() ? 'Guardar' : 'Crear producto'"
        [form]="form"
        [save]="save"
        [codeFields]="{ 'menu_items.sku_taken': 'sku' }"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="menuItemName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="menuItemName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <label for="menuItemCategory" class="block font-medium mb-2">Categoría</label>
                <p-select inputId="menuItemCategory" formControlName="categoryId" [options]="options()" placeholder="Elegir categoría" appendTo="body" styleClass="w-full" />
                <app-field-error [control]="form.controls.categoryId" />
            </div>

            <div>
                <label for="menuItemPrice" class="block font-medium mb-2">Precio</label>
                <p-inputnumber inputId="menuItemPrice" formControlName="price" mode="decimal" locale="es-AR" [minFractionDigits]="2" [maxFractionDigits]="2" styleClass="w-full" inputStyleClass="w-full" />
                <app-field-error [control]="form.controls.price" />
            </div>

            <div>
                <label for="menuItemSku" class="block font-medium mb-2">SKU (opcional)</label>
                <input pInputText id="menuItemSku" autocomplete="off" formControlName="sku" class="w-full" />
                <app-field-error [control]="form.controls.sku" />
            </div>

            <div>
                <label for="menuItemDescription" class="block font-medium mb-2">Descripción (opcional)</label>
                <input pInputText id="menuItemDescription" autocomplete="off" formControlName="description" class="w-full" />
                <app-field-error [control]="form.controls.description" />
            </div>
        </div>
    </app-entity-dialog>`
})
export class MenuItemDialog implements OnInit {
    private readonly menuItems = inject(MenuItemsApi);

    /** `null` para un alta. */
    readonly item = input<MenuItem | null>(null);

    readonly categories = input.required<Category[]>();

    readonly saved = output<MenuItem>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    /** Las categorías activas y la que ya tiene el producto (RU-03-03). */
    protected readonly options = computed(() =>
        this.categories()
            .filter((category) => category.isActive || category.id === this.item()?.categoryId)
            .map((category) => ({ value: category.id, label: category.isActive ? category.name : `${category.name} (inactiva)` }))
    );

    protected readonly form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
        categoryId: new FormControl<number | null>(null, Validators.required),
        price: new FormControl<number | null>(null, [Validators.required, Validators.min(0), Validators.max(9999999999.99)]),
        sku: new FormControl('', { nonNullable: true, validators: Validators.maxLength(50) }),
        description: new FormControl('', { nonNullable: true, validators: Validators.maxLength(500) })
    });

    ngOnInit(): void {
        const item = this.item();

        if (item) {
            this.form.setValue({ name: item.name, categoryId: item.categoryId, price: item.price, sku: item.sku ?? '', description: item.description ?? '' });
        }
    }

    protected readonly save = (): Observable<MenuItem> => {
        const { name, categoryId, price, sku, description } = this.form.getRawValue();
        // Los validadores garantizan que la categoría y el precio están cargados.
        const data = { categoryId: categoryId!, price: price!, name, sku: sku.trim() || null, description: description.trim() || null };
        const item = this.item();

        return item ? this.menuItems.update(item.id, { ...data, version: item.version }) : this.menuItems.create(data);
    };
}
