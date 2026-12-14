import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormArray, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ButtonModule } from '@openng/optimus-ui/button';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { SelectModule } from '@openng/optimus-ui/select';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { Observable, catchError, map, of, startWith, switchMap } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { Notifier } from '@/app/core/notifications/notifier';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { FieldError } from '@/app/shared/field-error/field-error';
import { MoneyPipe } from '@/app/shared/format/format.pipes';
import { comboPrice } from '@/app/shared/money/money';
import { QuantityInput } from '@/app/shared/quantity-input/quantity-input';
import { StateView } from '@/app/shared/state-view/state-view';
import { DISCOUNT_TYPE_NAMES, DiscountType } from '../discounts/discounts-api';
import { MenuItem, MenuItemsApi } from '../menu-items/menu-items-api';
import { Combo, ComboData, ComboItem, CombosApi } from './combos-api';

type Row = FormGroup<{ menuItemId: FormControl<number | null>; quantity: FormControl<number | null> }>;

/** Un producto no se repite: se indica su cantidad. */
function uniqueProducts(rows: AbstractControl): ValidationErrors | null {
    const ids = (rows as FormArray<Row>).controls.map((row) => row.controls.menuItemId.value).filter((id) => id !== null);

    return new Set(ids).size < ids.length ? { duplicateProduct: true } : null;
}

function newRow(item?: ComboItem): Row {
    return new FormGroup({
        menuItemId: new FormControl<number | null>(item?.menuItemId ?? null, Validators.required),
        quantity: new FormControl<number | null>(item?.quantity ?? 1, [Validators.required, Validators.min(0.001), Validators.max(999999999.999)])
    });
}

@Component({
    selector: 'app-combo-dialog',
    imports: [ReactiveFormsModule, ButtonModule, InputNumberModule, InputTextModule, SelectModule, TextareaModule, EntityDialog, FieldError, MoneyPipe, QuantityInput, StateView],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="combo() ? 'Editar combo' : 'Nuevo combo'"
        [submitLabel]="combo() ? 'Guardar' : 'Crear combo'"
        width="42rem"
        [form]="form"
        [codeFields]="{ 'combos.discount_exceeds_price': 'discountValue' }"
        [save]="save"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="comboName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="comboName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <label for="comboDescription" class="block font-medium mb-2">Descripción (opcional)</label>
                <textarea pTextarea id="comboDescription" formControlName="description" rows="2" class="w-full"></textarea>
                <app-field-error [control]="form.controls.description" />
            </div>

            <fieldset class="flex flex-col gap-3 border-0 p-0 m-0">
                <legend class="font-medium mb-2">Productos</legend>

                <app-state-view [loading]="products.isLoading()" [error]="products.error()" (retry)="products.reload()">
                    <div formArrayName="items" class="flex flex-col gap-3">
                        @for (row of rows.controls; track row; let index = $index) {
                            <div [formGroupName]="index" class="grid grid-cols-[1fr_auto] sm:grid-cols-[1fr_11rem_auto] gap-2 items-start">
                                <div class="col-span-2 sm:col-span-1 min-w-0">
                                    <p-select
                                        [inputId]="'comboProduct' + index"
                                        [ariaLabel]="'Producto ' + (index + 1)"
                                        formControlName="menuItemId"
                                        [options]="options()"
                                        placeholder="Elegir producto"
                                        [filter]="true"
                                        filterBy="label"
                                        appendTo="body"
                                        styleClass="w-full min-h-[44px] items-center"
                                    />
                                    <app-field-error [control]="row.controls.menuItemId" />
                                    @if (isRepeated(index)) {
                                        <small class="block mt-1 text-red-700 dark:text-red-400" role="alert">El producto ya está en el combo.</small>
                                    }
                                </div>

                                <div>
                                    <app-quantity-input [inputId]="'comboQuantity' + index" [control]="row.controls.quantity" />
                                    <app-field-error [control]="row.controls.quantity" />
                                </div>

                                <p-button icon="pi pi-trash" severity="danger" [text]="true" [rounded]="true" ariaLabel="Quitar producto" title="Quitar" styleClass="min-h-[44px] min-w-[44px]" (onClick)="rows.removeAt(index)" />
                            </div>
                        }
                    </div>

                    <p-button label="Agregar producto" icon="pi pi-plus" [outlined]="true" styleClass="min-h-[44px] mt-3" (onClick)="add()" />
                </app-state-view>
            </fieldset>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-6">
                <div>
                    <label for="comboDiscountType" class="block font-medium mb-2">Tipo de descuento</label>
                    <p-select inputId="comboDiscountType" formControlName="discountType" [options]="types" appendTo="body" styleClass="w-full" />
                    <app-field-error [control]="form.controls.discountType" />
                </div>

                <div>
                    <label for="comboDiscountValue" class="block font-medium mb-2">{{ form.controls.discountType.value === 'PERCENTAGE' ? 'Porcentaje' : 'Importe' }}</label>
                    <p-inputnumber inputId="comboDiscountValue" formControlName="discountValue" mode="decimal" locale="es-AR" [maxFractionDigits]="2" styleClass="w-full" inputStyleClass="w-full" />
                    <app-field-error [control]="form.controls.discountValue" />
                </div>
            </div>

            <dl class="grid grid-cols-[1fr_auto] gap-x-4 gap-y-1 m-0 border-t border-surface pt-4" aria-live="polite">
                <dt>Precio de lista</dt>
                <dd class="m-0 text-right">{{ price() ? (price()!.listPrice | money) : '—' }}</dd>
                <dt>Descuento</dt>
                <dd class="m-0 text-right">{{ price()?.discountAmount != null ? (price()!.discountAmount! | money) : '—' }}</dd>
                <dt class="font-semibold">Precio final</dt>
                <dd class="m-0 text-right font-semibold">{{ price()?.finalPrice != null ? (price()!.finalPrice! | money) : '—' }}</dd>
            </dl>

            <div>
                <span class="block font-medium mb-2">Imagen (opcional)</span>
                <div class="flex items-center gap-4">
                    @if (imageUrl(); as url) {
                        <img [src]="url" alt="Imagen actual del combo" class="w-24 h-24 object-cover rounded-border" />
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
                <small class="block mt-1 text-muted-color">JPEG, PNG o WebP de hasta 2 MB. {{ combo() ? 'Se guarda al elegirla.' : 'Se guarda al crear el combo.' }} Sin imagen, la carta muestra las de sus productos.</small>
            </div>
        </div>
    </app-entity-dialog>`
})
export class ComboDialog implements OnInit {
    private readonly combos = inject(CombosApi);
    private readonly menuItems = inject(MenuItemsApi);
    private readonly notifier = inject(Notifier);

    /** La imagen se guarda al elegirla y cambia la versión del combo: se sigue la última. */
    private readonly current = signal<Combo | null>(null);

    /** En un alta, la imagen elegida espera a que exista el combo. La vista previa es `data:`, que admite la CSP. */
    private readonly pending = signal<{ file: File; url: string } | null>(null);

    protected readonly imageUrl = computed(() => this.pending()?.url ?? (this.current() ?? this.combo())?.imageUrl ?? null);
    protected readonly uploading = signal(false);

    /** La imagen ya quedó guardada: el listado cambió aunque no se guarde el formulario. */
    readonly imageChanged = output<void>();

    /** `null` para un alta. */
    readonly combo = input<Combo | null>(null);

    readonly saved = output<Combo>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly types = Object.entries(DISCOUNT_TYPE_NAMES).map(([value, label]) => ({ value, label }));

    protected readonly rows = new FormArray<Row>([], uniqueProducts);

    // Los límites según el tipo y el mínimo de unidades los valida la API (RU-G-01).
    protected readonly form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] }),
        description: new FormControl('', { nonNullable: true, validators: Validators.maxLength(500) }),
        items: this.rows,
        discountType: new FormControl<DiscountType>('PERCENTAGE', { nonNullable: true, validators: Validators.required }),
        discountValue: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01), Validators.max(9999999999.99)])
    });

    // Se ofrecen todos: el combo admite productos que hoy no se venden.
    protected readonly products = rxResource({ stream: () => this.menuItems.all() });

    private readonly byId = computed(() => new Map<number, MenuItem>((this.products.hasValue() ? this.products.value() : []).map((product) => [product.id, product])));

    protected readonly options = computed(() => [...this.byId().values()].map((product) => ({ value: product.id, label: product.isOffered ? product.name : `${product.name} (no se ofrece)` })));

    private readonly values = toSignal(
        this.form.valueChanges.pipe(
            startWith(null),
            map(() => this.form.getRawValue())
        ),
        { requireSync: true }
    );

    protected readonly price = computed(() => {
        // Se vuelve a leer al cargar el diálogo con un combo existente.
        this.values();
        const { items, discountType, discountValue } = this.form.getRawValue();

        return comboPrice(
            items.map((row) => ({ unitPrice: (row.menuItemId === null ? undefined : this.byId().get(row.menuItemId)?.price) ?? null, quantity: row.quantity })),
            discountType,
            discountValue
        );
    });

    ngOnInit(): void {
        const combo = this.combo();

        this.current.set(combo);

        if (combo) {
            combo.items.forEach((item) => this.rows.push(newRow(item)));
            const { name, description, discountType, discountValue } = combo;
            this.form.patchValue({ name, description: description ?? '', discountType, discountValue });
        } else {
            this.add();
        }
    }

    protected add(): void {
        this.rows.push(newRow());
    }

    /** Señala la segunda aparición y las siguientes. */
    protected isRepeated(index: number): boolean {
        const id = this.rows.at(index).controls.menuItemId.value;

        return id !== null && this.rows.controls.findIndex((row) => row.controls.menuItemId.value === id) < index;
    }

    protected readonly save = (): Observable<Combo> => {
        const { name, description, items, discountType, discountValue } = this.form.getRawValue();
        // Los validadores garantizan que cada línea y el valor están completos.
        const data: ComboData = {
            name,
            description: description || null,
            discountType,
            discountValue: discountValue!,
            items: items.map((row) => ({ menuItemId: row.menuItemId!, quantity: row.quantity! }))
        };
        const combo = this.current() ?? this.combo();

        if (combo) {
            return this.combos.update(combo.id, { ...data, isActive: combo.isActive, version: combo.version });
        }

        // El combo queda creado aunque falle la imagen: se avisa y se puede cargar al editarlo.
        const image = this.pending()?.file;

        return this.combos.create(data).pipe(
            switchMap((created) =>
                image
                    ? this.combos.setImage(created.id, image).pipe(
                          catchError((error: unknown) => {
                              this.notifier.warn('Combo creado sin imagen', error instanceof ApiError ? error.message : 'Puede cargarla al editarlo.');
                              return of(created);
                          })
                      )
                    : of(created)
            )
        );
    };

    protected upload(picker: HTMLInputElement): void {
        const file = picker.files?.[0];
        const combo = this.current();

        picker.value = '';

        if (!file) {
            return;
        }

        if (file.size > 2 * 1024 * 1024) {
            this.notifier.warn('Imagen demasiado grande', 'No puede superar los 2 MB.');
            return;
        }

        if (combo) {
            this.change(this.combos.setImage(combo.id, file));
        } else {
            const reader = new FileReader();
            reader.onload = () => this.pending.set({ file, url: reader.result as string });
            reader.readAsDataURL(file);
        }
    }

    protected removeImage(): void {
        const combo = this.current();

        if (combo) {
            this.change(this.combos.removeImage(combo.id));
        } else {
            this.pending.set(null);
        }
    }

    private change(request: Observable<Combo>): void {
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
