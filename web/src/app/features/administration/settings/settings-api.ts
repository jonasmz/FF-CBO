import { Injectable, inject } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { AppSettings, RestaurantSettings } from '@/app/core/settings/app-settings';

/** Datos editables de la configuración, con la versión leída (RU-G-06). */
export type SettingsChanges = Pick<RestaurantSettings, 'name' | 'address' | 'phone' | 'email' | 'currencyCode' | 'requiresReversalApproval' | 'version'>;

@Injectable({ providedIn: 'root' })
export class SettingsApi {
    private readonly api = inject(ApiClient);
    private readonly settings = inject(AppSettings);

    get(): Observable<RestaurantSettings> {
        return this.settings.load();
    }

    update(changes: SettingsChanges): Observable<RestaurantSettings> {
        return this.api.put<RestaurantSettings>('/settings', changes).pipe(tap((saved) => this.settings.apply(saved)));
    }
}
