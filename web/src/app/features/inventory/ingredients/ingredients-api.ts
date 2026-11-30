import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export interface Ingredient {
    id: number;
    name: string;
    baseUnit: string;
    unitPrice: number;
    /** Solo cambia mediante movimientos de stock. Puede ser negativo. */
    stockQuantity: number;
    isActive: boolean;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export type IngredientData = Pick<Ingredient, 'name' | 'baseUnit' | 'unitPrice'>;

export type StockMovementType = 'PURCHASE' | 'SALE' | 'WASTE' | 'ADJUSTMENT' | 'RETURN';

export interface StockMovement {
    id: number;
    ingredientId: number;
    movementType: StockMovementType;
    /** Negativa cuando resta. */
    quantityDelta: number;
    unitCost: number | null;
    reason: string | null;
    userId: number | null;
    employeeId: number | null;
    occurredAt: string;
}

@Injectable({ providedIn: 'root' })
export class IngredientsApi {
    private readonly api = inject(ApiClient);

    /** Todos, incluidos los inactivos, ordenados por nombre. */
    all(): Observable<Ingredient[]> {
        return this.api.getAll<Ingredient>('/ingredients');
    }

    get(id: number): Observable<Ingredient> {
        return this.api.get<Ingredient>(`/ingredients/${id}`);
    }

    create(data: IngredientData): Observable<Ingredient> {
        return this.api.post<Ingredient>('/ingredients', data);
    }

    /** Reemplaza los datos y el estado. */
    update(id: number, changes: IngredientData & Pick<Ingredient, 'isActive' | 'version'>): Observable<Ingredient> {
        return this.api.put<Ingredient>(`/ingredients/${id}`, changes);
    }

    /** Del más reciente al más antiguo. */
    movements(id: number, request: PageRequest): Observable<Page<StockMovement>> {
        return this.api.getPage<StockMovement>(`/ingredients/${id}/movements`, request);
    }

    /** `quantity` es la cantidad perdida, en positivo. */
    recordWaste(id: number, data: { quantity: number; reason: string }): Observable<StockMovement> {
        return this.api.post<StockMovement>(`/ingredients/${id}/waste`, data);
    }

    /** `quantityDelta` suma al stock, o resta si es negativa. */
    recordAdjustment(id: number, data: { quantityDelta: number; reason: string }): Observable<StockMovement> {
        return this.api.post<StockMovement>(`/ingredients/${id}/adjustments`, data);
    }
}
