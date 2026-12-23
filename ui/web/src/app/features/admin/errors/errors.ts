import { Component } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { SimulatedCallRow } from './simulated-call-row';
import { SIMULATED_CALL_GROUPS } from './simulated-calls';

// Triggers each kind of error on purpose, through the admin endpoints only, to see how the app, logs and traces show it.
@Component({
  selector: 'app-admin-errors',
  imports: [MatButton, RouterLink, SimulatedCallRow],
  template: `
    <div class="mx-auto flex max-w-3xl flex-col gap-8">
      <header class="flex flex-col gap-2">
        <h1>Health and errors</h1>
        <p>
          Cause an error on purpose and see what comes back. Nothing here touches bookings. Search
          the logs or traces for the trace id to follow a call.
        </p>
      </header>

      @for (group of groups; track group.title) {
        <section>
          <h2 class="text-xl">{{ group.title }}</h2>
          <div class="divide-y divide-outline-variant">
            @for (call of group.calls; track call.name) {
              <app-simulated-call-row [call]="call" />
            }
          </div>
        </section>
      }

      <section class="flex flex-col gap-4">
        <h2 class="text-xl">In the browser</h2>
        <p class="text-sm text-on-surface-variant">
          The first three show nothing on the page: open the browser console to see them. The last
          one leaves this page.
        </p>
        <div class="flex flex-wrap gap-3">
          <button matButton="outlined" (click)="throwError()">Exception in a click</button>
          <button matButton="outlined" (click)="rejectPromise()">Unhandled promise</button>
          <a matButton="outlined" routerLink="broken-page">Page that fails to load</a>
          <a matButton="outlined" routerLink="no-such-page">Unknown page</a>
        </div>
      </section>
    </div>
  `,
})
export default class AdminErrors {
  protected readonly groups = SIMULATED_CALL_GROUPS;

  protected throwError(): void {
    throw new Error('Simulated exception in a click.');
  }

  protected rejectPromise(): void {
    void Promise.reject(new Error('Simulated unhandled promise.'));
  }
}
