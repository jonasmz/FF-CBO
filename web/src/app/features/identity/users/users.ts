import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from '@openng/optimus-ui/button';
import { TagModule } from '@openng/optimus-ui/tag';
import { finalize } from 'rxjs';
import { ApiError } from '@/app/core/api/api-error';
import { PageRequest } from '@/app/core/api/page';
import { AuthService } from '@/app/core/auth/auth.service';
import { ROLE_NAMES } from '@/app/core/auth/session';
import { SessionStore } from '@/app/core/auth/session-store';
import { Notifier } from '@/app/core/notifications/notifier';
import { Confirm } from '@/app/shared/confirm/confirm';
import { DateTimePipe } from '@/app/shared/format/format.pipes';
import { PagedTable } from '@/app/shared/paged-table/paged-table';
import { UserDialog } from './user-dialog';
import { UserEmployeeDialog } from './user-employee-dialog';
import { UserAccount, UsersApi } from './users-api';

@Component({
    selector: 'app-users',
    imports: [ButtonModule, TagModule, PagedTable, UserDialog, UserEmployeeDialog, DateTimePipe],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="card">
            <div class="flex flex-wrap items-center justify-between gap-4 mb-4">
                <h1 class="text-2xl! m-0!">Usuarios</h1>
                <p-button label="Nuevo usuario" icon="pi pi-plus" (onClick)="open(null)" />
            </div>

            <app-paged-table [source]="source" emptyMessage="No hay usuarios.">
                <ng-template #columns>
                    <tr>
                        <th>Correo</th>
                        <th>Rol</th>
                        <th>Estado</th>
                        <th>Último ingreso</th>
                        <th class="text-right!">Acciones</th>
                    </tr>
                </ng-template>
                <ng-template #row let-user>
                    <tr>
                        <td class="break-all">{{ user.email }}</td>
                        <td>{{ roleName(user) }}</td>
                        <td>
                            <div class="flex flex-wrap gap-1">
                                <p-tag [value]="user.isActive ? 'Activo' : 'Inactivo'" [severity]="user.isActive ? 'success' : 'secondary'" />
                                @if (!user.hasPassword) {
                                    <p-tag value="Sin contraseña" severity="warn" />
                                }
                            </div>
                        </td>
                        <td>{{ user.lastLoginAt ? (user.lastLoginAt | dateTime) : 'Nunca' }}</td>
                        <td>
                            <div class="flex justify-end gap-1">
                                <p-button icon="pi pi-pencil" [text]="true" [rounded]="true" [ariaLabel]="'Editar ' + user.email" title="Editar" [disabled]="changing()" (onClick)="open(user)" />
                                <p-button icon="pi pi-id-card" [text]="true" [rounded]="true" [ariaLabel]="'Vincular empleado a ' + user.email" title="Empleado vinculado" [disabled]="changing()" (onClick)="linking.set(user)" />
                                @if (user.isActive) {
                                    <p-button icon="pi pi-ban" severity="danger" [text]="true" [rounded]="true" [ariaLabel]="'Desactivar ' + user.email" title="Desactivar" [disabled]="changing()" (onClick)="deactivate(user)" />
                                } @else {
                                    <p-button icon="pi pi-check" severity="success" [text]="true" [rounded]="true" [ariaLabel]="'Activar ' + user.email" title="Activar" [disabled]="changing()" (onClick)="setActive(user, true)" />
                                }
                            </div>
                        </td>
                    </tr>
                </ng-template>
            </app-paged-table>
        </div>

        @if (editing(); as dialog) {
            <app-user-dialog [user]="dialog.user" (saved)="onSaved(dialog.user, $event)" (outdated)="close(true)" (closed)="close(false)" />
        }

        @if (linking(); as user) {
            <app-user-employee-dialog [user]="user" (saved)="onLinked($event)" (outdated)="close(true)" (closed)="close(false)" />
        }`
})
export class Users {
    private readonly users = inject(UsersApi);
    private readonly auth = inject(AuthService);
    private readonly session = inject(SessionStore);
    private readonly router = inject(Router);
    private readonly notifier = inject(Notifier);
    private readonly confirm = inject(Confirm);

    private readonly table = viewChild.required(PagedTable);

    protected readonly source = (request: PageRequest) => this.users.list(request);

    /** `null` con el diálogo cerrado; `user: null` para un alta. */
    protected readonly editing = signal<{ user: UserAccount | null } | null>(null);

    /** Usuario cuyo empleado se está editando. */
    protected readonly linking = signal<UserAccount | null>(null);

    protected readonly changing = signal(false);

    protected roleName(user: UserAccount): string {
        return ROLE_NAMES[user.role];
    }

    protected open(user: UserAccount | null): void {
        this.editing.set({ user });
    }

    protected close(reload: boolean): void {
        this.editing.set(null);
        this.linking.set(null);

        if (reload) {
            this.table().reload();
        }
    }

    protected onSaved(previous: UserAccount | null, user: UserAccount): void {
        const current = this.session.user();

        if (previous && current?.userId === user.id) {
            // Un cambio de rol cierra las sesiones de la cuenta.
            if (user.role !== previous.role) {
                this.leave('Cambió su rol. Inicie sesión nuevamente.');
                return;
            }

            this.session.setUser({ ...current, email: user.email });
        }

        if (previous) {
            this.notifier.success('Usuario guardado', user.email);
        } else {
            this.notifier.success('Usuario creado', `Se envió a ${user.email} el enlace para definir su contraseña.`);
        }

        this.close(true);
    }

    protected onLinked(user: UserAccount): void {
        this.notifier.success(user.employeeId === null ? 'Usuario sin empleado' : 'Empleado vinculado', user.email);
        this.close(true);
    }

    protected async deactivate(user: UserAccount): Promise<void> {
        const own = this.session.user()?.userId === user.id;
        const accepted = await this.confirm.ask({
            header: 'Desactivar usuario',
            message: own ? `${user.email} es su propia cuenta: no podrá volver a ingresar y se cerrará su sesión. ¿Desactivarla?` : `${user.email} no podrá ingresar y se cerrarán sus sesiones. ¿Desactivar este usuario?`,
            acceptLabel: 'Desactivar',
            danger: true
        });

        if (accepted) {
            this.setActive(user, false);
        }
    }

    protected setActive(user: UserAccount, active: boolean): void {
        if (this.changing()) {
            return;
        }

        this.changing.set(true);
        this.users
            .setActive(user.id, active)
            .pipe(finalize(() => this.changing.set(false)))
            .subscribe({
                next: () => {
                    if (!active && this.session.user()?.userId === user.id) {
                        this.leave('Su cuenta quedó desactivada.');
                        return;
                    }

                    this.notifier.success(active ? 'Usuario activado' : 'Usuario desactivado', user.email);
                    this.table().reload();
                },
                error: (error: ApiError) => {
                    // Los demás avisos los muestra el interceptor.
                    if (error.status === 404 || error.status === 422) {
                        this.notifier.warn(active ? 'No se pudo activar' : 'No se pudo desactivar', error.message);
                    }

                    this.table().reload();
                }
            });
    }

    private leave(reason: string): void {
        this.auth.endSession().subscribe(() => {
            this.notifier.warn('Sesión cerrada', reason);
            this.router.navigateByUrl('/auth/login');
        });
    }
}
