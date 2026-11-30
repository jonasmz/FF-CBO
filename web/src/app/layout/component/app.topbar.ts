import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { StyleClassModule } from '@openng/optimus-ui/styleclass';
import { AppConfigurator } from './app.configurator';
import { AuthService } from '@/app/core/auth/auth.service';
import { Role } from '@/app/core/auth/session';
import { SessionStore } from '@/app/core/auth/session-store';
import { LayoutService } from '@/app/layout/service/layout.service';

@Component({
    selector: 'app-topbar',
    standalone: true,
    imports: [RouterModule, StyleClassModule, AppConfigurator],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="layout-topbar">
        <div class="layout-topbar-logo-container">
            <button type="button" class="layout-menu-button layout-topbar-action" aria-label="Menú" (click)="layoutService.onMenuToggle()">
                <i class="pi pi-bars"></i>
            </button>
            <a class="layout-topbar-logo" routerLink="/">Buena Onda</a>
        </div>

        <div class="layout-topbar-actions">
            <button type="button" class="layout-topbar-action" [attr.aria-label]="layoutService.isDarkTheme() ? 'Usar modo claro' : 'Usar modo oscuro'" (click)="layoutService.toggleDarkMode()">
                <i [class]="layoutService.isDarkTheme() ? 'pi pi-moon' : 'pi pi-sun'"></i>
            </button>
            <div class="relative">
                <button
                    type="button"
                    class="layout-topbar-action layout-topbar-action-highlight"
                    aria-label="Personalizar apariencia"
                    pStyleClass="@next"
                    enterFromClass="hidden"
                    enterActiveClass="animate-scalein"
                    leaveToClass="hidden"
                    leaveActiveClass="animate-fadeout"
                    [hideOnOutsideClick]="true"
                >
                    <i class="pi pi-palette"></i>
                </button>
                <app-configurator />
            </div>
            @if (user(); as session) {
                <div class="flex items-center gap-2">
                    <div class="hidden sm:flex flex-col items-end leading-tight">
                        <span class="font-medium">{{ session.email }}</span>
                        <small class="text-muted-color">{{ roleNames[session.role] }}</small>
                    </div>
                    <button type="button" class="layout-topbar-action" aria-label="Cerrar sesión" title="Cerrar sesión" [disabled]="leaving()" (click)="logout()">
                        <i [class]="leaving() ? 'pi pi-spinner pi-spin' : 'pi pi-sign-out'"></i>
                    </button>
                </div>
            } @else {
                <a class="layout-topbar-action" routerLink="/auth/login" aria-label="Iniciar sesión" title="Iniciar sesión">
                    <i class="pi pi-sign-in"></i>
                </a>
            }
        </div>
    </div>`
})
export class AppTopbar {
    readonly layoutService = inject(LayoutService);

    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);

    protected readonly user = inject(SessionStore).user;
    protected readonly leaving = signal(false);
    protected readonly roleNames: Record<Role, string> = { ADMIN: 'Administrador', CASHIER: 'Cajero' };

    protected logout(): void {
        this.leaving.set(true);
        this.auth.logout().subscribe(() => {
            this.leaving.set(false);
            this.router.navigateByUrl('/auth/login');
        });
    }
}
