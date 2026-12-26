import { Component, computed, input } from '@angular/core';
import { BookingStatus } from '../../core/booking-models';

const LOOKS: Record<BookingStatus, string> = {
  Requested: 'border border-primary text-primary',
  Confirmed: 'bg-primary-container text-on-primary-container',
  Declined: 'bg-surface-container-highest text-on-surface-variant',
  Cancelled: 'bg-surface-container-highest text-on-surface-variant',
};

@Component({
  selector: 'app-booking-status-label',
  template: `<span class="rounded-full px-3 py-1 text-sm font-medium {{ look() }}">{{
    status()
  }}</span>`,
})
export class BookingStatusLabel {
  readonly status = input.required<BookingStatus>();

  protected readonly look = computed(() => LOOKS[this.status()]);
}
