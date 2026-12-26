import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterOutlet } from '@angular/router';
import { SessionService } from '../../core/session';

// The parent route of every page that needs a signed-in user. The API is what refuses anyone else.
@Component({
  selector: 'app-signed-in-area',
  imports: [MatButton, RouterOutlet],
  template: `
    @if (open()) {
      <router-outlet />
    } @else {
      <section class="flex flex-col items-center gap-4 py-12 text-center">
        <h1>Sign in to continue</h1>
        <p>You come back to this page afterwards.</p>
        <a matButton="filled" [href]="session.signInUrl()">Sign in</a>
      </section>
    }
  `,
})
export default class SignedInArea {
  protected readonly session = inject(SessionService);

  // A page stays open when its session ends, so nothing typed there is lost.
  protected readonly open = computed(() => this.session.signedIn() || this.session.ended());
}
