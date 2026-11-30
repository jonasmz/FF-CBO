import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SelectButtonModule } from '@openng/optimus-ui/selectbutton';
import { LayoutService, MenuMode } from '@/app/layout/service/layout.service';
import { PresetName, presets, primaryColors, surfaces } from '@/app/layout/service/theme';

@Component({
    selector: 'app-configurator',
    standalone: true,
    imports: [FormsModule, SelectButtonModule],
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <div class="flex flex-col gap-4">
            <div>
                <span class="text-sm text-muted-color font-semibold">Color principal</span>
                <div class="pt-2 flex gap-2 flex-wrap justify-start">
                    @for (color of colors(); track color.name) {
                        <button
                            type="button"
                            [title]="color.label"
                            [attr.aria-label]="color.label"
                            [attr.aria-pressed]="color.name === config().primary"
                            (click)="selectPrimary($event, color.name)"
                            [class.outline]="color.name === config().primary"
                            [class.outline-primary]="color.name === config().primary"
                            class="cursor-pointer w-5 h-5 rounded-full flex shrink-0 items-center justify-center outline-offset-1 shadow"
                            [style.background-color]="color.name === 'noir' ? 'var(--text-color)' : color.palette[500]"
                        ></button>
                    }
                </div>
            </div>
            <div>
                <span class="text-sm text-muted-color font-semibold">Superficie</span>
                <div class="pt-2 flex gap-2 flex-wrap justify-start">
                    @for (surface of surfaces; track surface.name) {
                        <button
                            type="button"
                            [title]="surface.label"
                            [attr.aria-label]="surface.label"
                            [attr.aria-pressed]="surface.name === selectedSurface()"
                            (click)="selectSurface($event, surface.name)"
                            [class.outline]="surface.name === selectedSurface()"
                            [class.outline-primary]="surface.name === selectedSurface()"
                            class="cursor-pointer w-5 h-5 rounded-full flex shrink-0 items-center justify-center p-0 outline-offset-1"
                            [style.background-color]="surface.palette[500]"
                        ></button>
                    }
                </div>
            </div>
            <div class="flex flex-col gap-2">
                <span class="text-sm text-muted-color font-semibold">Estilo</span>
                <p-selectbutton [options]="presetOptions" [ngModel]="config().preset" (ngModelChange)="selectPreset($event)" [allowEmpty]="false" size="small" />
            </div>
            <div class="flex flex-col gap-2">
                <span class="text-sm text-muted-color font-semibold">Menú</span>
                <p-selectbutton [options]="menuModeOptions" [ngModel]="config().menuMode" (ngModelChange)="selectMenuMode($event)" [allowEmpty]="false" size="small" />
            </div>
        </div>
    `,
    host: {
        class: 'hidden absolute top-13 right-0 w-72 p-4 bg-surface-0 dark:bg-surface-900 border border-surface rounded-border origin-top shadow-[0px_3px_5px_rgba(0,0,0,0.02),0px_0px_2px_rgba(0,0,0,0.05),0px_1px_4px_rgba(0,0,0,0.08)]'
    }
})
export class AppConfigurator {
    private readonly layoutService = inject(LayoutService);

    readonly config = this.layoutService.layoutConfig;

    readonly colors = computed(() => primaryColors(this.config().preset));

    /** Sin elección, el tema usa pizarra en modo claro y zinc en modo oscuro. */
    readonly selectedSurface = computed(() => this.config().surface ?? (this.config().darkTheme ? 'zinc' : 'slate'));

    readonly surfaces = surfaces;

    readonly presetOptions = Object.keys(presets);

    readonly menuModeOptions: { label: string; value: MenuMode }[] = [
        { label: 'Fijo', value: 'static' },
        { label: 'Superpuesto', value: 'overlay' }
    ];

    selectPrimary(event: Event, name: string): void {
        // El clic no debe llegar al documento, que cierra el panel.
        event.stopPropagation();
        this.layoutService.setPrimary(name);
    }

    selectSurface(event: Event, name: string): void {
        event.stopPropagation();
        this.layoutService.setSurface(name);
    }

    selectPreset(preset: PresetName): void {
        this.layoutService.setPreset(preset);
    }

    selectMenuMode(menuMode: MenuMode): void {
        this.layoutService.setMenuMode(menuMode);
    }
}
