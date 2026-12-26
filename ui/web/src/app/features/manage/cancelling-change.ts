import { Injectable, inject } from '@angular/core';
import { dateOf, shortDay, timeOf } from '../../core/dates';
import { affectedBookings } from '../../core/problem';
import { Confirmation } from '../../shared/components/confirm-dialog';

// A change that can cancel Bookings. The API refuses it at first and lists them, and does it when asked again.
@Injectable({ providedIn: 'root' })
export class CancellingChange {
  private readonly confirmation = inject(Confirmation);

  // False when the user backs out after seeing the Bookings.
  async run(change: (cancelBookings: boolean) => Promise<unknown>): Promise<boolean> {
    try {
      await change(false);
      return true;
    } catch (error) {
      const bookings = affectedBookings(error);
      if (!bookings) {
        throw error;
      }
      const isSure = await this.confirmation.ask({
        title: 'This cancels bookings',
        text: 'To keep one, go back and move it to another specialist first. The customers are told by email.',
        lines: bookings.map(({ startsAt, serviceName, specialistName }) => {
          const who = specialistName ? ` with ${specialistName}` : '';
          return `${shortDay(dateOf(startsAt))}, ${timeOf(startsAt)}: ${serviceName}${who}`;
        }),
        yes: bookings.length === 1 ? 'Cancel this booking' : `Cancel ${bookings.length} bookings`,
      });
      if (isSure) {
        await change(true);
      }
      return isSure;
    }
  }
}
