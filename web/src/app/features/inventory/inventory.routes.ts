import { Routes } from '@angular/router';

/** Pantallas de `/inventory`, reservadas a ADMIN por la ruta que las carga. */
export const inventoryRoutes: Routes = [
    { path: '', pathMatch: 'full', redirectTo: 'ingredients' },
    { path: 'ingredients', title: 'Ingredientes · Buena Onda', loadComponent: () => import('./ingredients/ingredients').then((m) => m.Ingredients) },
    { path: 'ingredients/:id', title: 'Movimientos de stock · Buena Onda', loadComponent: () => import('./ingredients/ingredient-detail').then((m) => m.IngredientDetail) },
    { path: 'recipes/:menuItemId', title: 'Receta · Buena Onda', loadComponent: () => import('./recipes/recipe-editor').then((m) => m.RecipeEditor) }
];
