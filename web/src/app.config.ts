import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import localeEsAr from '@angular/common/locales/es-AR';
import { ApplicationConfig, DOCUMENT, LOCALE_ID, inject, provideAppInitializer, provideZonelessChangeDetection } from '@angular/core';
import { provideRouter, withEnabledBlockingInitialNavigation, withInMemoryScrolling } from '@angular/router';
import Aura from '@openng/optimus-ui-themes/aura';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { provideOptimus } from '@openng/optimus-ui/config';
import { errorInterceptor } from '@/app/core/api/error.interceptor';
import { authInterceptor } from '@/app/core/auth/auth.interceptor';
import { AuthService } from '@/app/core/auth/auth.service';
import { optimusEs } from '@/app/core/i18n/optimus-es';
import { keepNumberOnEnter } from '@/app/core/library/number-input-enter';
import { fixToastPositionStyle } from '@/app/core/library/toast-style';
import { appRoutes } from './app.routes';

registerLocaleData(localeEsAr);

/** Nombres de los botones que la librería dibuja solo con un icono. */
const accessibleNames = {
    dialog: { pcCloseButton: { root: { 'aria-label': 'Cerrar' } } },
    inputNumber: { incrementButton: { 'aria-label': 'Aumentar' }, decrementButton: { 'aria-label': 'Disminuir' } }
};

export const appConfig: ApplicationConfig = {
    providers: [
        provideRouter(appRoutes, withInMemoryScrolling({ anchorScrolling: 'enabled', scrollPositionRestoration: 'enabled' }), withEnabledBlockingInitialNavigation()),
        provideHttpClient(withFetch(), withInterceptors([authInterceptor, errorInterceptor])),
        provideAppInitializer(() => inject(AuthService).restore()),
        provideZonelessChangeDetection(),
        provideAppInitializer(() => keepNumberOnEnter(inject(DOCUMENT))),
        provideAppInitializer(fixToastPositionStyle),
        { provide: LOCALE_ID, useValue: 'es-AR' },
        provideOptimus({ theme: { preset: Aura, options: { darkModeSelector: '.app-dark' } }, translation: optimusEs, pt: accessibleNames }),
        MessageService,
        ConfirmationService
    ]
};
