import { computed, Injectable, signal } from '@angular/core';
import { applyThemeColors, PresetName, presets, primaryColorNames, surfaces, ThemeColors } from './theme';

export type MenuMode = 'static' | 'overlay';

export interface LayoutConfig extends ThemeColors {
    darkTheme: boolean;
    menuMode: MenuMode;
}

interface LayoutState {
    staticMenuDesktopInactive: boolean;
    overlayMenuActive: boolean;
    mobileMenuActive: boolean;
    activePath: string | null;
}

const STORAGE_KEY = 'buena-onda.appearance';

const DEFAULT_CONFIG: LayoutConfig = {
    preset: 'Aura',
    primary: 'emerald',
    surface: null,
    darkTheme: false,
    menuMode: 'static'
};

/** Lee la apariencia guardada y descarta los valores que no se reconozcan. */
function loadConfig(): LayoutConfig {
    let stored: Partial<LayoutConfig>;

    try {
        stored = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}') ?? {};
    } catch {
        return DEFAULT_CONFIG;
    }

    return {
        preset: Object.keys(presets).includes(stored.preset!) ? stored.preset! : DEFAULT_CONFIG.preset,
        primary: primaryColorNames.includes(stored.primary!) ? stored.primary! : DEFAULT_CONFIG.primary,
        surface: surfaces.some((s) => s.name === stored.surface) ? stored.surface! : DEFAULT_CONFIG.surface,
        darkTheme: stored.darkTheme === true,
        menuMode: stored.menuMode === 'overlay' ? 'overlay' : DEFAULT_CONFIG.menuMode
    };
}

@Injectable({
    providedIn: 'root'
})
export class LayoutService {
    private readonly config = signal(loadConfig());

    readonly layoutConfig = this.config.asReadonly();

    readonly isDarkTheme = computed(() => this.config().darkTheme);

    readonly layoutState = signal<LayoutState>({
        staticMenuDesktopInactive: false,
        overlayMenuActive: false,
        mobileMenuActive: false,
        activePath: null
    });

    /** Menú desplegado sobre el contenido. */
    readonly isSidebarActive = computed(() => this.layoutState().overlayMenuActive || this.layoutState().mobileMenuActive);

    constructor() {
        // Al cargar se aplica sin transición: con la pestaña oculta el navegador la aborta.
        this.applyDarkTheme(this.isDarkTheme());
        applyThemeColors(this.config());
    }

    toggleDarkMode(): void {
        const dark = !this.isDarkTheme();
        this.save({ darkTheme: dark });

        if (!document.startViewTransition || document.visibilityState !== 'visible') {
            this.applyDarkTheme(dark);
            return;
        }

        // Si el navegador omite la animación, `ready` se rechaza; el tema se aplica igual.
        document.startViewTransition(() => this.applyDarkTheme(dark)).ready.catch(() => undefined);
    }

    setPreset(preset: PresetName): void {
        this.save({ preset });
        applyThemeColors(this.config());
    }

    setPrimary(primary: string): void {
        this.save({ primary });
        applyThemeColors(this.config());
    }

    setSurface(surface: string): void {
        this.save({ surface });
        applyThemeColors(this.config());
    }

    setMenuMode(menuMode: MenuMode): void {
        this.save({ menuMode });
        this.layoutState.update((state) => ({ ...state, staticMenuDesktopInactive: false, overlayMenuActive: false }));
    }

    onMenuToggle(): void {
        if (!this.isDesktop()) {
            this.layoutState.update((state) => ({ ...state, mobileMenuActive: !state.mobileMenuActive }));
        } else if (this.config().menuMode === 'overlay') {
            this.layoutState.update((state) => ({ ...state, overlayMenuActive: !state.overlayMenuActive }));
        } else {
            this.layoutState.update((state) => ({ ...state, staticMenuDesktopInactive: !state.staticMenuDesktopInactive }));
        }
    }

    closeMenu(): void {
        this.layoutState.update((state) => ({ ...state, overlayMenuActive: false, mobileMenuActive: false }));
    }

    isDesktop(): boolean {
        return window.innerWidth > 991;
    }

    private save(changes: Partial<LayoutConfig>): void {
        this.config.update((config) => ({ ...config, ...changes }));
        localStorage.setItem(STORAGE_KEY, JSON.stringify(this.config()));
    }

    private applyDarkTheme(dark: boolean): void {
        document.documentElement.classList.toggle('app-dark', dark);
    }
}
