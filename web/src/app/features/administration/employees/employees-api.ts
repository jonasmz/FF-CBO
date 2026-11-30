import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClient } from '@/app/core/api/api-client';
import { Page, PageRequest } from '@/app/core/api/page';

export interface Employee {
    id: number;
    employeeCode: string | null;
    firstName: string;
    lastName: string;
    /** Solo lo recibe ADMIN. */
    phone: string | null;
    isActive: boolean;
    createdAt: string;
    updatedAt: string;
    /** Se envía al editar. */
    version: string;
}

export type EmployeeData = Pick<Employee, 'employeeCode' | 'firstName' | 'lastName' | 'phone'>;

@Injectable({ providedIn: 'root' })
export class EmployeesApi {
    private readonly api = inject(ApiClient);

    list(request: PageRequest): Observable<Page<Employee>> {
        return this.api.getPage<Employee>('/employees', request);
    }

    /** Catálogo completo, incluidos los inactivos, para los selectores. */
    all(): Observable<Employee[]> {
        return this.api.getAll<Employee>('/employees');
    }

    create(data: EmployeeData): Observable<Employee> {
        return this.api.post<Employee>('/employees', data);
    }

    update(id: number, changes: EmployeeData & { version: string }): Observable<Employee> {
        return this.api.put<Employee>(`/employees/${id}`, changes);
    }

    setActive(id: number, active: boolean): Observable<void> {
        return this.api.post<void>(`/employees/${id}/${active ? 'activate' : 'deactivate'}`);
    }
}
