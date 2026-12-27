import { Component, computed, inject, input, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { Service } from '../../core/booking-models';
import { dateOf, longDay, timeOf } from '../../core/dates';
import { money } from '../../core/money';
import { SessionService } from '../../core/session';

// What is about to be booked, and the button that does it or asks to sign in first.
@Component({
  selector: 'app-booking-bar',
  imports: [MatButton],
  host: {
    class:
      'sticky bottom-0 z-10 flex flex-wrap items-center justify-between gap-4 rounded-xl bg-primary-container p-4 text-on-primary-container',
  },
  template: `
    <div>
      <h2 class="text-lg font-medium">{{ what() }}</h2>
      <p>{{ when() }}</p>
      <p>{{ service().durationMinutes }} min, {{ money(service()) }}</p>
    </div>
    <div class="flex flex-wrap items-center gap-3">
      <ng-content />
      @if (session.signedIn()) {
        <button matButton="filled" [disabled]="sending()" (click)="book.emit()">
          {{ isRequest() ? 'Send request' : 'Book' }}
        </button>
      } @else {
        <a matButton="filled" [href]="session.signInUrl()">
          Sign in to {{ isRequest() ? 'send the request' : 'book' }}
        </a>
      }
    </div>
  `,
})
export class BookingBar {
  readonly service = input.required<Service>();
  readonly specialistName = input<string>();
  readonly startsAt = input.required<string>();
  readonly isRequest = input.required<boolean>();
  readonly sending = input(false);
  readonly book = output();

  protected readonly session = inject(SessionService);
  protected readonly money = money;
  protected readonly what = computed(() => {
    const [service, specialist] = [this.service().name, this.specialistName()];
    return specialist ? `${service} with ${specialist}` : service;
  });
  protected readonly when = computed(
    () => `${longDay(dateOf(this.startsAt()))}, ${timeOf(this.startsAt())}`,
  );
}
