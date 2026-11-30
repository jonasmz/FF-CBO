import { ChangeDetectionStrategy, Component, OnInit, inject, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { Observable } from 'rxjs';
import { FieldError } from '@/app/shared/field-error/field-error';
import { EntityDialog } from '@/app/shared/entity-dialog/entity-dialog';
import { CategoriesApi, Category } from './categories-api';

@Component({
    selector: 'app-category-dialog',
    imports: [ReactiveFormsModule, InputTextModule, FieldError, EntityDialog],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<app-entity-dialog
        [header]="category() ? 'Editar categoría' : 'Nueva categoría'"
        [submitLabel]="category() ? 'Guardar' : 'Crear categoría'"
        [form]="form"
        [save]="save"
        [codeFields]="{ 'categories.name_taken': 'name' }"
        (saved)="saved.emit($event)"
        (outdated)="outdated.emit()"
        (closed)="closed.emit()"
    >
        <div [formGroup]="form" class="flex flex-col gap-6">
            <div>
                <label for="categoryName" class="block font-medium mb-2">Nombre</label>
                <input pInputText id="categoryName" autocomplete="off" formControlName="name" class="w-full" />
                <app-field-error [control]="form.controls.name" />
            </div>

            <div>
                <label for="categoryDescription" class="block font-medium mb-2">Descripción (opcional)</label>
                <input pInputText id="categoryDescription" autocomplete="off" formControlName="description" class="w-full" />
                <app-field-error [control]="form.controls.description" />
            </div>
        </div>
    </app-entity-dialog>`
})
export class CategoryDialog implements OnInit {
    private readonly categories = inject(CategoriesApi);

    /** `null` para un alta. */
    readonly category = input<Category | null>(null);

    readonly saved = output<Category>();

    readonly outdated = output<void>();

    readonly closed = output<void>();

    protected readonly form = new FormGroup({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
        description: new FormControl('', { nonNullable: true, validators: Validators.maxLength(255) })
    });

    ngOnInit(): void {
        const category = this.category();

        if (category) {
            this.form.setValue({ name: category.name, description: category.description ?? '' });
        }
    }

    protected readonly save = (): Observable<Category> => {
        const { name, description } = this.form.getRawValue();
        const data = { name, description: description.trim() || null };
        const category = this.category();

        return category ? this.categories.update(category.id, { ...data, isActive: category.isActive, version: category.version }) : this.categories.create(data);
    };
}
