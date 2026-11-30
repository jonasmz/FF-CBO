import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { StyleClassModule } from '@openng/optimus-ui/styleclass';
import { TagModule } from '@openng/optimus-ui/tag';
import { AppConfigurator } from './app.configurator';
import { AuthService } from '@/app/core/auth/auth.service';
import { ROLE_NAMES } from '@/app/core/auth/session';
import { SessionStore } from '@/app/core/auth/session-store';
import { CashState } from '@/app/core/cash/cash-state';
import { AppSettings } from '@/app/core/settings/app-settings';
import { LayoutService } from '@/app/layout/service/layout.service';

@Component({
    selector: 'app-topbar',
    standalone: true,
    imports: [RouterModule, StyleClassModule, TagModule, AppConfigurator],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `<div class="layout-topbar">
        <div class="layout-topbar-logo-container">
            <button type="button" class="layout-menu-button layout-topbar-action" aria-label="Menú" (click)="layoutService.onMenuToggle()">
                <i class="pi pi-bars"></i>
            </button>
            <a class="layout-topbar-logo" routerLink="/">{{ restaurantName() }}</a>
        </div>

        <div class="layout-topbar-actions">
            @if (cashSession() !== undefined) {
                <a routerLink="/cash" class="flex items-center min-h-[44px] min-w-[44px] justify-center" role="status" [attr.aria-label]="cashSession() ? 'Caja abierta' : 'Caja cerrada'">
                    <p-tag [severity]="cashSession() ? 'success' : 'secondary'" [icon]="cashSession() ? 'pi pi-lock-open' : 'pi pi-lock'">
                        <span class="hidden sm:inline">{{ cashSession() ? 'Caja abierta' : 'Caja cerrada' }}</span>
                    </p-tag>
                </a>
            }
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
            }
        </div>
    </div>`
})
export class AppTopbar {
    readonly layoutService = inject(LayoutService);

    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);

    protected readonly user = inject(SessionStore).user;
    protected readonly restaurantName = inject(AppSettings).name;
    protected readonly cashSession = inject(CashState).session;
    protected readonly leaving = signal(false);
    protected readonly roleNames = ROLE_NAMES;

    protected logout(): void {
        this.leaving.set(true);
        this.auth.logout().subscribe(() => {
            this.leaving.set(false);
            this.router.navigateByUrl('/auth/login');
        });
    }
}
