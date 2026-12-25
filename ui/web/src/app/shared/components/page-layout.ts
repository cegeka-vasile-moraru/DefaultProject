import { Component, inject } from '@angular/core';
import { SessionService } from '../../core/session';
import { NavBar } from './navigation/desktop/nav-bar';
import { MobileNavBar } from './navigation/mobile/mobile-nav-bar';
import { PageFooter } from './page-footer';

// The app shell, rendered once around the router outlet; pages only provide their content.
@Component({
  selector: 'app-page-layout',
  imports: [MobileNavBar, NavBar, PageFooter],
  host: { class: 'flex min-h-dvh flex-col' },
  template: `
    <header class="sticky top-0 z-10 border-b border-outline-variant bg-surface">
      <app-nav-bar class="hidden md:flex" />
      <app-mobile-nav-bar class="flex md:hidden" />
    </header>
    @if (session.ended()) {
      <p role="alert" class="bg-surface-container px-6 py-3">
        Your session ended.
        <a [href]="session.signInUrl()" class="text-primary underline">Sign in again</a>
      </p>
    }
    <main class="flex-1 p-6">
      <ng-content />
    </main>
    <app-page-footer />
  `,
})
export class PageLayout {
  protected readonly session = inject(SessionService);
}
