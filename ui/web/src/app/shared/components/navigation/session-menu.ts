import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { SessionService } from '../../../core/session';

@Component({
  selector: 'app-session-menu',
  imports: [MatButton],
  host: { class: 'flex items-center gap-2' },
  template: `
    @if (session.signedIn()) {
      <span class="max-w-40 truncate text-sm">{{ session.name() }}</span>
      <!-- A real form, not a call: the browser has to follow the redirect that signs out at Auth0 too. -->
      <form method="post" action="/api/auth/logout">
        <button matButton type="submit">Sign out</button>
      </form>
    } @else {
      <a matButton [href]="session.signInUrl()">Sign in</a>
    }
  `,
})
export class SessionMenu {
  protected readonly session = inject(SessionService);
}
