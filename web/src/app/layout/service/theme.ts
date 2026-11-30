import { $t } from '@openng/optimus-ui-themes';
import Aura from '@openng/optimus-ui-themes/aura';
import Lara from '@openng/optimus-ui-themes/lara';
import Nora from '@openng/optimus-ui-themes/nora';

export const presets = { Aura, Lara, Nora } as const;

export type PresetName = keyof typeof presets;

export type Palette = Partial<Record<0 | 50 | 100 | 200 | 300 | 400 | 500 | 600 | 700 | 800 | 900 | 950, string>>;

export interface ThemeColor {
    name: string;
    label: string;
    palette: Palette;
}

export interface ThemeColors {
    preset: PresetName;
    primary: string;
    surface: string | null;
}

const primaryNames: [name: string, label: string][] = [
    ['emerald', 'Esmeralda'],
    ['green', 'Verde'],
    ['lime', 'Lima'],
    ['orange', 'Naranja'],
    ['amber', 'Ámbar'],
    ['yellow', 'Amarillo'],
    ['teal', 'Verde azulado'],
    ['cyan', 'Cian'],
    ['sky', 'Celeste'],
    ['blue', 'Azul'],
    ['indigo', 'Índigo'],
    ['violet', 'Violeta'],
    ['purple', 'Púrpura'],
    ['fuchsia', 'Fucsia'],
    ['pink', 'Rosa'],
    ['rose', 'Carmesí']
];

/** `noir` usa la paleta de superficie como color principal. */
export const primaryColorNames = ['noir', ...primaryNames.map(([name]) => name)];

export const surfaces: ThemeColor[] = [
    {
        name: 'slate',
        label: 'Pizarra',
        palette: {
            0: '#ffffff',
            50: '#f8fafc',
            100: '#f1f5f9',
            200: '#e2e8f0',
            300: '#cbd5e1',
            400: '#94a3b8',
            500: '#64748b',
            600: '#475569',
            700: '#334155',
            800: '#1e293b',
            900: '#0f172a',
            950: '#020617'
        }
    },
    {
        name: 'gray',
        label: 'Gris',
        palette: {
            0: '#ffffff',
            50: '#f9fafb',
            100: '#f3f4f6',
            200: '#e5e7eb',
            300: '#d1d5db',
            400: '#9ca3af',
            500: '#6b7280',
            600: '#4b5563',
            700: '#374151',
            800: '#1f2937',
            900: '#111827',
            950: '#030712'
        }
    },
    {
        name: 'zinc',
        label: 'Zinc',
        palette: {
            0: '#ffffff',
            50: '#fafafa',
            100: '#f4f4f5',
            200: '#e4e4e7',
            300: '#d4d4d8',
            400: '#a1a1aa',
            500: '#71717a',
            600: '#52525b',
            700: '#3f3f46',
            800: '#27272a',
            900: '#18181b',
            950: '#09090b'
        }
    },
    {
        name: 'neutral',
        label: 'Neutro',
        palette: {
            0: '#ffffff',
            50: '#fafafa',
            100: '#f5f5f5',
            200: '#e5e5e5',
            300: '#d4d4d4',
            400: '#a3a3a3',
            500: '#737373',
            600: '#525252',
            700: '#404040',
            800: '#262626',
            900: '#171717',
            950: '#0a0a0a'
        }
    },
    {
        name: 'stone',
        label: 'Piedra',
        palette: {
            0: '#ffffff',
            50: '#fafaf9',
            100: '#f5f5f4',
            200: '#e7e5e4',
            300: '#d6d3d1',
            400: '#a8a29e',
            500: '#78716c',
            600: '#57534e',
            700: '#44403c',
            800: '#292524',
            900: '#1c1917',
            950: '#0c0a09'
        }
    },
    {
        name: 'soho',
        label: 'Soho',
        palette: {
            0: '#ffffff',
            50: '#ececec',
            100: '#dedfdf',
            200: '#c4c4c6',
            300: '#adaeb0',
            400: '#97979b',
            500: '#7f8084',
            600: '#6a6b70',
            700: '#55565b',
            800: '#3f4046',
            900: '#2c2c34',
            950: '#16161d'
        }
    },
    {
        name: 'viva',
        label: 'Viva',
        palette: {
            0: '#ffffff',
            50: '#f3f3f3',
            100: '#e7e7e8',
            200: '#cfd0d0',
            300: '#b7b8b9',
            400: '#9fa1a1',
            500: '#87898a',
            600: '#6e7173',
            700: '#565a5b',
            800: '#3e4244',
            900: '#262b2c',
            950: '#0e1315'
        }
    },
    {
        name: 'ocean',
        label: 'Océano',
        palette: {
            0: '#ffffff',
            50: '#fbfcfc',
            100: '#F7F9F8',
            200: '#EFF3F2',
            300: '#DADEDD',
            400: '#B1B7B6',
            500: '#828787',
            600: '#5F7274',
            700: '#415B61',
            800: '#29444E',
            900: '#183240',
            950: '#0c1920'
        }
    }
];

export function primaryColors(preset: PresetName): ThemeColor[] {
    const primitive = presets[preset].primitive as unknown as Record<string, Palette>;

    return [{ name: 'noir', label: 'Negro', palette: {} }, ...primaryNames.map(([name, label]) => ({ name, label, palette: primitive[name] }))];
}

function primaryExtension({ preset, primary }: ThemeColors) {
    const color = primaryColors(preset).find((c) => c.name === primary)!;

    if (color.name === 'noir') {
        return {
            semantic: {
                primary: {
                    50: '{surface.50}',
                    100: '{surface.100}',
                    200: '{surface.200}',
                    300: '{surface.300}',
                    400: '{surface.400}',
                    500: '{surface.500}',
                    600: '{surface.600}',
                    700: '{surface.700}',
                    800: '{surface.800}',
                    900: '{surface.900}',
                    950: '{surface.950}'
                },
                colorScheme: {
                    light: {
                        primary: {
                            color: '{primary.950}',
                            contrastColor: '#ffffff',
                            hoverColor: '{primary.800}',
                            activeColor: '{primary.700}'
                        },
                        highlight: {
                            background: '{primary.950}',
                            focusBackground: '{primary.700}',
                            color: '#ffffff',
                            focusColor: '#ffffff'
                        }
                    },
                    dark: {
                        primary: {
                            color: '{primary.50}',
                            contrastColor: '{primary.950}',
                            hoverColor: '{primary.200}',
                            activeColor: '{primary.300}'
                        },
                        highlight: {
                            background: '{primary.50}',
                            focusBackground: '{primary.300}',
                            color: '{primary.950}',
                            focusColor: '{primary.950}'
                        }
                    }
                }
            }
        };
    } else {
        if (preset === 'Nora') {
            return {
                semantic: {
                    primary: color.palette,
                    colorScheme: {
                        light: {
                            primary: {
                                color: '{primary.700}',
                                contrastColor: '#ffffff',
                                hoverColor: '{primary.800}',
                                activeColor: '{primary.900}'
                            },
                            highlight: {
                                background: '{primary.700}',
                                focusBackground: '{primary.800}',
                                color: '#ffffff',
                                focusColor: '#ffffff'
                            }
                        },
                        dark: {
                            primary: {
                                color: '{primary.500}',
                                contrastColor: '{surface.900}',
                                hoverColor: '{primary.400}',
                                activeColor: '{primary.300}'
                            },
                            highlight: {
                                background: '{primary.500}',
                                focusBackground: '{primary.400}',
                                color: '{surface.900}',
                                focusColor: '{surface.900}'
                            }
                        }
                    }
                }
            };
        } else {
            return {
                semantic: {
                    primary: color.palette,
                    colorScheme: {
                        light: {
                            primary: {
                                color: '{primary.700}',
                                contrastColor: '#ffffff',
                                hoverColor: '{primary.800}',
                                activeColor: '{primary.900}'
                            },
                            highlight: {
                                background: '{primary.50}',
                                focusBackground: '{primary.100}',
                                color: '{primary.700}',
                                focusColor: '{primary.800}'
                            }
                        },
                        dark: {
                            primary: {
                                color: '{primary.400}',
                                contrastColor: '{surface.900}',
                                hoverColor: '{primary.300}',
                                activeColor: '{primary.200}'
                            },
                            highlight: {
                                background: 'color-mix(in srgb, {primary.400}, transparent 84%)',
                                focusBackground: 'color-mix(in srgb, {primary.400}, transparent 76%)',
                                color: 'rgba(255,255,255,.87)',
                                focusColor: 'rgba(255,255,255,.87)'
                            }
                        }
                    }
                }
            };
        }
    }
}

/**
 * Ajustes sobre los estilos: contraste de al menos 4,5:1 en modo claro y paginador táctil (RU-G-16).
 */
function accessibilityExtension(preset: PresetName) {
    const solid = (color: string) => ({ background: `{${color}.700}`, color: '#ffffff' });
    const tinted = (color: string) => ({ color: `{${color}.800}` });
    const notice = (color: string) => ({ color: `{${color}.800}`, outlined: { color: `{${color}.800}` }, simple: { color: `{${color}.800}` } });
    // Nora pinta los avisos con fondo sólido; solo el amarillo queda claro.
    const messages = preset === 'Nora' ? { warn: { background: '{yellow.800}' } } : { info: notice('blue'), success: notice('green'), warn: notice('yellow'), error: notice('red') };
    const toasts = preset === 'Nora' ? { warn: { background: '{yellow.800}' } } : { info: tinted('blue'), success: tinted('green'), warn: tinted('yellow'), error: tinted('red') };
    const tags = preset === 'Aura' ? { warn: tinted('orange') } : { success: solid('green'), info: solid('sky'), warn: solid('orange'), danger: solid('red') };

    return {
        components: {
            button: {
                colorScheme: {
                    light: {
                        root: { danger: { ...solid('red'), borderColor: '{red.700}', hoverBackground: '{red.800}', hoverBorderColor: '{red.800}', activeBackground: '{red.900}', activeBorderColor: '{red.900}' } },
                        outlined: { danger: { color: '{red.700}' } },
                        text: { danger: { color: '{red.700}' } }
                    }
                }
            },
            message: { colorScheme: { light: messages } },
            toast: { colorScheme: { light: toasts } },
            tag: { colorScheme: { light: tags } },
            togglebutton: { colorScheme: { light: { root: { color: '{surface.600}' } } } },
            paginator: { navButton: { width: '44px', height: '44px' } }
        }
    };
}

export function applyThemeColors(colors: ThemeColors): void {
    $t()
        .preset(presets[colors.preset])
        .preset(primaryExtension(colors))
        .preset(accessibilityExtension(colors.preset))
        .surfacePalette(surfaces.find((s) => s.name === colors.surface)?.palette)
        .use({ useDefaultOptions: true });
}
