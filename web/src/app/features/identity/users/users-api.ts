import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';
import { Role } from '@/app/core/auth/session';

export interface UserAccount {
    id: number;
    email: string;
    role: Role;
    isActive: boolean;
    /** `false` mientras no la defina con el enlace que recibe. */
    hasPassword: boolean;
    employeeId: number | null;
    lastLoginAt: string | null;
    createdAt: string;
    updatedAt: string;
    /** Cambia con cada modificación, también al iniciar sesión. */
    version: string;
}

@Injectable({ providedIn: 'root' })
export class UsersApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest): Observable<Page<UserAccount>> {
        return this.api.getPage<UserAccount>('/users', request);
    }

    all(): Observable<UserAccount[]> {
        return this.api.getAll<UserAccount>('/users');
    }

    create(email: string, role: Role): Observable<UserAccount> {
        return this.api.post<UserAccount>('/users', { email, role });
    }

    update(id: number, changes: { email: string; role: Role; version: string }): Observable<UserAccount> {
        return this.api.put<UserAccount>(`/users/${id}`, changes);
    }

    /** `null` desvincula; un empleado distinto reemplaza al anterior. */
    linkEmployee(id: number, employeeId: number | null): Observable<UserAccount> {
        return this.api.put<UserAccount>(`/users/${id}/employee`, { employeeId });
    }

    setActive(id: number, active: boolean): Observable<void> {
        return this.api.post<void>(`/users/${id}/${active ? 'activate' : 'deactivate'}`);
    }
}
