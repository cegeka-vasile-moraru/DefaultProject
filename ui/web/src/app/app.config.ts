import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { bffInterceptor } from './core/bff.interceptor';
import { correlationIdInterceptor } from './core/correlation-id.interceptor';
import { RuntimeConfigService } from './core/runtime-config';
import { SessionService } from './core/session';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([correlationIdInterceptor, bffInterceptor])),
    provideAppInitializer(() => inject(RuntimeConfigService).load()),
    provideAppInitializer(() => inject(SessionService).load()),
  ],
};
