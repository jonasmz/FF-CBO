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

/** Empleado que se crea y vincula junto con el usuario. */
export interface NewEmployee {
    employeeCode: string | null;
    firstName: string;
    lastName: string;
    phone: string | null;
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

    /** Sin `password`, el usuario recibe por correo un enlace para definirla. */
    create(email: string, role: Role, password?: string, employee?: NewEmployee): Observable<UserAccount> {
        return this.api.post<UserAccount>('/users', { email, role, password, employee });
    }

    update(id: number, changes: { email: string; role: Role; version: string; password?: string }): Observable<UserAccount> {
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
