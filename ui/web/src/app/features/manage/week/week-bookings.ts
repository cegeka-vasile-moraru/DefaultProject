import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { Api } from '../../../core/api';
import { Booking, Specialist, WorkWeek } from '../../../core/booking-models';
import { dateOf, shortDay, timeOf } from '../../../core/dates';
import { BookingStatusLabel } from '../../../shared/components/booking-status-label';
import { Confirmation } from '../../../shared/components/confirm-dialog';
import { Notices } from '../../../shared/components/notices';
import { ManagedOrganization } from '../managed-organization';

@Component({
  selector: 'app-week-bookings',
  imports: [BookingStatusLabel, MatButton, MatMenu, MatMenuItem, MatMenuTrigger],
  template: `
    <section class="flex flex-col gap-3">
      <h2 class="text-xl">Bookings</h2>
      <ul class="divide-y divide-outline-variant">
        @for (row of rows(); track row.booking.id) {
          @let booking = row.booking;
          <li class="flex flex-wrap items-center justify-between gap-4 py-3">
            <div>
              <h3 class="text-base font-medium">{{ row.when }}</h3>
              <p>
                {{ booking.serviceName }}
                @if (booking.specialistName) {
                  with {{ booking.specialistName }}
                }
              </p>
            </div>
            <div class="flex flex-wrap items-center gap-2">
              <app-booking-status-label [status]="booking.status" />
              @if (row.isOpen) {
                @if (week().isConfirmed) {
                  <button
                    matButton="outlined"
                    [matMenuTriggerFor]="menu"
                    [disabled]="busy()"
                    [attr.aria-label]="(row.isRequest ? 'Assign ' : 'Move ') + row.when"
                  >
                    {{ row.isRequest ? 'Assign' : 'Move' }}
                  </button>
                  <mat-menu #menu="matMenu">
                    @for (specialist of row.others; track specialist.id) {
                      <button mat-menu-item (click)="assign(booking, specialist)">
                        {{ specialist.name }}
                      </button>
                    } @empty {
                      <button mat-menu-item disabled>Nobody else performs this service</button>
                    }
                  </mat-menu>
                }
                <button
                  matButton
                  [disabled]="busy()"
                  [attr.aria-label]="(row.isRequest ? 'Decline ' : 'Cancel ') + row.when"
                  (click)="close(booking)"
                >
                  {{ row.isRequest ? 'Decline' : 'Cancel' }}
                </button>
              }
            </div>
          </li>
        } @empty {
          <li class="py-3">There are no bookings in this week.</li>
        }
      </ul>
    </section>
  `,
})
export class WeekBookings {
  private readonly api = inject(Api);
  private readonly confirmation = inject(Confirmation);
  private readonly notices = inject(Notices);
  private readonly organization = inject(ManagedOrganization);

  readonly week = input.required<WorkWeek>();
  readonly changed = output();

  protected readonly busy = signal(false);
  private readonly specialists = httpResource<Specialist[]>(() =>
    this.api.url(`${this.organization.managePath()}/specialists`),
  );

  protected readonly rows = computed(() => {
    const specialists = this.specialists.hasValue() ? this.specialists.value() : [];
    return [...this.week().bookings]
      .sort((a, b) => Date.parse(a.startsAt) - Date.parse(b.startsAt))
      .map((booking) => ({
        booking,
        when: when(booking),
        isRequest: booking.status === 'Requested',
        isOpen:
          (booking.status === 'Requested' || booking.status === 'Confirmed') &&
          Date.parse(booking.startsAt) > Date.now(),
        others: specialists.filter(
          ({ id, isActive, serviceIds }) =>
            isActive && id !== booking.specialistId && serviceIds.includes(booking.serviceId),
        ),
      }));
  });

  protected assign(booking: Booking, { id, name }: Specialist): Promise<void> {
    return this.change(booking, 'assign', `${name} takes the booking.`, { specialistId: id });
  }

  protected async close(booking: Booking): Promise<void> {
    const isRequest = booking.status === 'Requested';
    const isSure = await this.confirmation.ask({
      title: isRequest ? 'Decline this request?' : 'Cancel this booking?',
      text: `${booking.serviceName}, ${when(booking)}. The customer is told by email.`,
      yes: isRequest ? 'Decline the request' : 'Cancel the booking',
    });
    if (isSure) {
      await (isRequest
        ? this.change(booking, 'decline', 'The request is declined.')
        : this.change(booking, 'cancel', 'The booking is cancelled.'));
    }
  }

  private async change(
    booking: Booking,
    action: 'assign' | 'decline' | 'cancel',
    done: string,
    body?: unknown,
  ): Promise<void> {
    this.busy.set(true);
    try {
      await this.api.post(
        `${this.organization.managePath()}/bookings/${booking.id}/${action}`,
        body,
      );
      this.notices.done(done);
    } catch (error) {
      this.notices.failed(error);
    } finally {
      this.busy.set(false);
      this.changed.emit();
    }
  }
}

function when({ startsAt, endsAt }: Booking): string {
  return `${shortDay(dateOf(startsAt))}, ${timeOf(startsAt)} to ${timeOf(endsAt)}`;
}
