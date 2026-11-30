import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import localeEsAr from '@angular/common/locales/es-AR';
import { ApplicationConfig, LOCALE_ID, inject, provideAppInitializer, provideZonelessChangeDetection } from '@angular/core';
import { provideRouter, withEnabledBlockingInitialNavigation, withInMemoryScrolling } from '@angular/router';
import Aura from '@openng/optimus-ui-themes/aura';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { provideOptimus } from '@openng/optimus-ui/config';
import { errorInterceptor } from '@/app/core/api/error.interceptor';
import { authInterceptor } from '@/app/core/auth/auth.interceptor';
import { AuthService } from '@/app/core/auth/auth.service';
import { optimusEs } from '@/app/core/i18n/optimus-es';
import { appRoutes } from './app.routes';

registerLocaleData(localeEsAr);

export const appConfig: ApplicationConfig = {
    providers: [
        provideRouter(appRoutes, withInMemoryScrolling({ anchorScrolling: 'enabled', scrollPositionRestoration: 'enabled' }), withEnabledBlockingInitialNavigation()),
        provideHttpClient(withFetch(), withInterceptors([authInterceptor, errorInterceptor])),
        provideAppInitializer(() => inject(AuthService).restore()),
        provideZonelessChangeDetection(),
        { provide: LOCALE_ID, useValue: 'es-AR' },
        provideOptimus({ theme: { preset: Aura, options: { darkModeSelector: '.app-dark' } }, translation: optimusEs }),
        MessageService,
        ConfirmationService
    ]
};
