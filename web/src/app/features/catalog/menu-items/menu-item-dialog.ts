import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { SelectModule } from '@openng/optimus-ui/select';
import { ButtonModule } from '@openng/optimus-ui/button';
import { Observable, catchError, of, switchMap } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { FieldError } from '@/app/shared/field-error/field-error';
import { Category } from '../categories/categories-api';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { MenuItem, MenuItemsApi } from './menu-items-api';

@Component({
    selector: 'app-menu-item-dialog',
    imports: [ReactiveFormsModule, ButtonModule, InputNumberModule, InputTextModule, SelectModule, FieldError, EntityDialog],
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
                <label for="menuItemDescription" class="block font-medium mb-2">Descripción</label>
                <textarea pInputText id="menuItemDescription" rows="3" formControlName="description" class="w-full" aria-describedby="menuItemDescriptionHelp"></textarea>
                <small id="menuItemDescriptionHelp" class="block mt-1 text-muted-color">Se muestra en la carta pública. Máximo 500 caracteres.</small>
                <app-field-error [control]="form.controls.description" />
            </div>

            <div>
                <span class="block font-medium mb-2">Imagen</span>
                <div class="flex items-center gap-4">
                    @if (imageUrl(); as url) {
                        <img [src]="url" alt="Imagen actual del producto" class="w-24 h-24 object-cover rounded-border" />
                    } @else {
                        <div class="w-24 h-24 rounded-border border border-surface flex items-center justify-center text-muted-color text-sm text-center">Sin imagen</div>
                    }
                    <div class="flex flex-col gap-2">
                        <input #picker type="file" accept="image/jpeg,image/png,image/webp" class="hidden" aria-label="Elegir imagen" (change)="upload(picker)" />
                        <p-button type="button" [label]="imageUrl() ? 'Cambiar imagen' : 'Cargar imagen'" icon="pi pi-upload" severity="secondary" [outlined]="true" [loading]="uploading()" [disabled]="uploading()" (onClick)="picker.click()" />
                        @if (imageUrl()) {
                            <p-button type="button" label="Quitar imagen" icon="pi pi-trash" severity="danger" [text]="true" [disabled]="uploading()" (onClick)="removeImage()" />
                        }
                    </div>
                </div>
                <small class="block mt-1 text-muted-color">JPEG, PNG o WebP de hasta 2 MB. {{ item() ? 'Se guarda al elegirla.' : 'Se guarda al crear el producto.' }}</small>
            </div>
        </div>
    </app-entity-dialog>`
})
export class MenuItemDialog implements OnInit {
    private readonly menuItems = inject(MenuItemsApi);
    private readonly notifier = inject(Notifier);

    /** La imagen se guarda al elegirla y cambia la versión del producto: se sigue la última. */
    private readonly current = signal<MenuItem | null>(null);

    /** En un alta, la imagen elegida espera a que exista el producto; se muestra desde el navegador. */
    private readonly pending = signal<{ file: File; url: string } | null>(null);

    protected readonly imageUrl = computed(() => this.pending()?.url ?? (this.current() ?? this.item())?.imageUrl ?? null);
    protected readonly uploading = signal(false);

    /** `null` para un alta. */
    readonly item = input<MenuItem | null>(null);

    readonly categories = input.required<Category[]>();

    readonly saved = output<MenuItem>();

    readonly outdated = output<void>();

    /** La imagen ya quedó guardada: el listado cambió aunque no se guarde el formulario. */
    readonly imageChanged = output<void>();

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

        this.current.set(item);

        if (item) {
            this.form.setValue({ name: item.name, categoryId: item.categoryId, price: item.price, sku: item.sku ?? '', description: item.description ?? '' });
        }
    }

    protected readonly save = (): Observable<MenuItem> => {
        const { name, categoryId, price, sku, description } = this.form.getRawValue();
        // Los validadores garantizan que la categoría y el precio están cargados.
        const data = { categoryId: categoryId!, price: price!, name, sku: sku.trim() || null, description: description.trim() || null };
        const item = this.current() ?? this.item();

        if (item) {
            return this.menuItems.update(item.id, { ...data, version: item.version });
        }

        // El producto queda creado aunque falle la imagen: se avisa y se puede cargar al editarlo.
        const image = this.pending()?.file;

        return this.menuItems.create(data).pipe(
            switchMap((created) =>
                image
                    ? this.menuItems.setImage(created.id, image).pipe(
                          catchError((error: unknown) => {
                              this.notifier.warn('Producto creado sin imagen', error instanceof ApiError ? error.message : 'Puede cargarla al editarlo.');
                              return of(created);
                          })
                      )
                    : of(created)
            )
        );
    };

    protected upload(picker: HTMLInputElement): void {
        const file = picker.files?.[0];
        const item = this.current();

        picker.value = '';

        if (!file) {
            return;
        }

        if (file.size > 2 * 1024 * 1024) {
            this.notifier.warn('Imagen demasiado grande', 'No puede superar los 2 MB.');
            return;
        }

        if (item) {
            this.change(this.menuItems.setImage(item.id, file));
        } else {
            this.setPending(file);
        }
    }

    protected removeImage(): void {
        const item = this.current();

        if (item) {
            this.change(this.menuItems.removeImage(item.id));
        } else {
            this.setPending(null);
        }
    }

    /** La vista previa es `data:`: la política de contenido del sitio no admite `blob:`. */
    private setPending(file: File | null): void {
        if (!file) {
            this.pending.set(null);
            return;
        }

        const reader = new FileReader();
        reader.onload = () => this.pending.set({ file, url: reader.result as string });
        reader.readAsDataURL(file);
    }

    private change(request: Observable<MenuItem>): void {
        this.uploading.set(true);
        request.subscribe({
            next: (updated) => {
                this.current.set(updated);
                this.uploading.set(false);
                this.imageChanged.emit();
            },
            error: (error: unknown) => {
                this.uploading.set(false);
                this.notifier.warn('No se pudo cambiar la imagen', error instanceof ApiError ? error.message : undefined);
            }
        });
    }
}
