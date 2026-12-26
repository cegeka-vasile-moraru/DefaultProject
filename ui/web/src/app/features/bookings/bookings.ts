import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { Api } from '../../core/api';
import { Booking } from '../../core/booking-models';
import { dateOf, longDay, timeOf } from '../../core/dates';
import { money } from '../../core/money';
import { BookingStatusLabel } from '../../shared/components/booking-status-label';
import { Confirmation } from '../../shared/components/confirm-dialog';
import { LoadState } from '../../shared/components/load-state';
import { Notices } from '../../shared/components/notices';

// The signed-in Customer's own Bookings, at every Organization.
@Component({
  selector: 'app-bookings',
  imports: [BookingStatusLabel, LoadState, MatButton, RouterLink],
  template: `
    <div class="mx-auto flex max-w-3xl flex-col gap-8">
      <h1>My bookings</h1>
      @if (bookings.hasValue()) {
        @for (group of groups(); track group.title) {
          <section class="flex flex-col gap-3">
            <h2 class="text-xl">{{ group.title }}</h2>
            <ul class="flex flex-col gap-3">
              @for (booking of group.bookings; track booking.id) {
                <li
                  class="flex flex-wrap items-center justify-between gap-4 rounded-xl border border-outline-variant p-4"
                >
                  <div class="flex min-w-0 flex-col gap-1">
                    <h3 class="text-base font-medium">
                      {{ longDay(dateOf(booking.startsAt)) }}, {{ timeOf(booking.startsAt) }} to
                      {{ timeOf(booking.endsAt) }}
                    </h3>
                    <p>
                      {{ booking.serviceName }}
                      @if (booking.specialistName) {
                        with {{ booking.specialistName }}
                      }
                      at
                      <a
                        class="text-primary underline"
                        [routerLink]="['/organizations', booking.organizationId]"
                        >{{ booking.organizationName }}</a
                      >
                    </p>
                    <p class="text-sm text-on-surface-variant">
                      {{ money(booking) }}
                    </p>
                  </div>
                  <div class="flex items-center gap-3">
                    <app-booking-status-label [status]="booking.status" />
                    @if (group.canCancel) {
                      <button
                        matButton="outlined"
                        [disabled]="cancelling()"
                        (click)="cancel(booking)"
                      >
                        Cancel
                      </button>
                    }
                  </div>
                </li>
              }
            </ul>
          </section>
        } @empty {
          <p>
            You have no bookings yet.
            <a class="text-primary underline" routerLink="/">Find an organization</a>
          </p>
        }
      } @else {
        <app-load-state [resource]="bookings" />
      }
    </div>
  `,
})
export default class Bookings {
  private readonly api = inject(Api);
  private readonly confirmation = inject(Confirmation);
  private readonly notices = inject(Notices);

  protected readonly longDay = longDay;
  protected readonly money = money;
  protected readonly dateOf = dateOf;
  protected readonly timeOf = timeOf;

  protected readonly bookings = httpResource<Booking[]>(() => this.api.url('/bookings'));
  protected readonly cancelling = signal(false);

  protected readonly groups = computed(() => {
    const bookings = this.bookings.hasValue() ? this.bookings.value() : [];
    const isUpcoming = ({ status, startsAt }: Booking) =>
      (status === 'Requested' || status === 'Confirmed') && Date.parse(startsAt) > Date.now();
    const byStart = (a: Booking, b: Booking) => Date.parse(a.startsAt) - Date.parse(b.startsAt);
    return [
      {
        title: 'Upcoming',
        canCancel: true,
        bookings: bookings.filter(isUpcoming).sort(byStart),
      },
      {
        title: 'Earlier and cancelled',
        canCancel: false,
        bookings: bookings.filter((booking) => !isUpcoming(booking)).sort((a, b) => byStart(b, a)),
      },
    ].filter((group) => group.bookings.length > 0);
  });

  protected async cancel(booking: Booking): Promise<void> {
    const isSure = await this.confirmation.ask({
      title: 'Cancel this booking?',
      text: `${booking.serviceName} at ${booking.organizationName}, ${longDay(dateOf(booking.startsAt))}, ${timeOf(booking.startsAt)}.`,
      yes: 'Cancel the booking',
      no: 'Keep it',
    });
    if (!isSure) {
      return;
    }
    this.cancelling.set(true);
    try {
      await this.api.post(`/organizations/${booking.organizationId}/bookings/${booking.id}/cancel`);
      this.notices.done('Your booking is cancelled.');
    } catch (error) {
      this.notices.failed(error);
    } finally {
      this.cancelling.set(false);
      this.bookings.reload();
    }
  }
}
