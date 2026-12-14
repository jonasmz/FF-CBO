import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';

export interface PublicCategory {
    id: number;
    name: string;
    description: string | null;
}

export interface PublicMenuItem {
    id: number;
    categoryId: number;
    name: string;
    description: string | null;
    price: number;
    /** Ruta de la imagen ilustrativa; `null` si el producto no tiene. */
    imageUrl: string | null;
}

export interface PublicCombo {
    id: number;
    name: string;
    description: string | null;
    listPrice: number;
    finalPrice: number;
    /** Imagen propia; `null` si no tiene. */
    imageUrl: string | null;
    items: { name: string; quantity: number; imageUrl: string | null }[];
}

/** Lectura del catálogo público. No hay ninguna operación de pedidos: el carrito es solo del navegador. */
@Injectable({ providedIn: 'root' })
export class PublicMenuApi {
    private readonly api = inject(ApiClient);

    categories(): Observable<PublicCategory[]> {
        return this.api.get<PublicCategory[]>('/public/categories');
    }

    combos(): Observable<PublicCombo[]> {
        return this.api.get<PublicCombo[]>('/public/combos');
    }

    items(categoryId: number | null, search: string): Observable<PublicMenuItem[]> {
        return this.api.getAll<PublicMenuItem>('/public/menu-items', { categoryId, search: search.trim() });
    }
}
