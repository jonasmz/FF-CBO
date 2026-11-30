import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';

export interface RecipeItem {
    ingredientId: number;
    /** En la unidad base del ingrediente. */
    quantityRequired: number;
}

export interface Recipe {
    menuItemId: number;
    /** Vacía si el producto no consume stock. */
    items: RecipeItem[];
}

@Injectable({ providedIn: 'root' })
export class RecipesApi {
    private readonly api = inject(ApiClient);

    get(menuItemId: number): Observable<Recipe> {
        return this.api.get<Recipe>(`/menu-items/${menuItemId}/recipe`);
    }

    /** Reemplaza la receta completa; sin ingredientes, la quita. */
    set(menuItemId: number, items: RecipeItem[]): Observable<Recipe> {
        return this.api.put<Recipe>(`/menu-items/${menuItemId}/recipe`, { items });
    }
}
