import { Injectable, signal } from '@angular/core';

interface LayoutState {
    staticMenuDesktopInactive: boolean;
    mobileMenuActive: boolean;
    activePath: string | null;
}

const THEME_KEY = 'buena-onda.theme';

@Injectable({
    providedIn: 'root'
})
export class LayoutService {
    readonly isDarkTheme = signal(localStorage.getItem(THEME_KEY) === 'dark');

    readonly layoutState = signal<LayoutState>({
        staticMenuDesktopInactive: false,
        mobileMenuActive: false,
        activePath: null
    });

    constructor() {
        // Al cargar se aplica sin transición: con la pestaña oculta el navegador la aborta.
        this.applyTheme(this.isDarkTheme());
    }

    toggleDarkMode(): void {
        const dark = !this.isDarkTheme();
        this.isDarkTheme.set(dark);
        localStorage.setItem(THEME_KEY, dark ? 'dark' : 'light');

        if (!document.startViewTransition || document.visibilityState !== 'visible') {
            this.applyTheme(dark);
            return;
        }

        // Si el navegador omite la animación, `ready` se rechaza; el tema se aplica igual.
        document.startViewTransition(() => this.applyTheme(dark)).ready.catch(() => undefined);
    }

    onMenuToggle(): void {
        if (this.isDesktop()) {
            this.layoutState.update((state) => ({ ...state, staticMenuDesktopInactive: !state.staticMenuDesktopInactive }));
        } else {
            this.layoutState.update((state) => ({ ...state, mobileMenuActive: !state.mobileMenuActive }));
        }
    }

    isDesktop(): boolean {
        return window.innerWidth > 991;
    }

    private applyTheme(dark: boolean): void {
        document.documentElement.classList.toggle('app-dark', dark);
    }
}
