import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';

interface CurrentUser {
  readonly signedIn: boolean;
  readonly name: string | null;
}

const ANONYMOUS: CurrentUser = { signedIn: false, name: null };

// Who is signed in, as the BFF says. The session itself is a cookie no script can read, and the tokens never reach
// the browser.
@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly user = signal(ANONYMOUS);
  private readonly hasEnded = signal(false);

  readonly signedIn = computed(() => this.user().signedIn);
  readonly name = computed(() => this.user().name);
  readonly ended = this.hasEnded.asReadonly();

  // A page of the BFF, not a route: open it with a plain link, so the browser can go on to Auth0 and come back here.
  readonly signInUrl = computed(() => {
    const url = this.router.lastSuccessfulNavigation()?.finalUrl?.toString() ?? '/';
    return `/api/auth/login?returnUrl=${encodeURIComponent(url)}`;
  });

  async load(): Promise<void> {
    this.user.set(await firstValueFrom(this.http.get<CurrentUser>('/api/auth/me')));
  }

  // The API refused a call as not signed in. Says so and leaves the page as it is: going to the login by itself could
  // loop, because Auth0 signs the user straight back in.
  expire(): void {
    if (this.signedIn()) {
      this.user.set(ANONYMOUS);
      this.hasEnded.set(true);
    }
  }
}
