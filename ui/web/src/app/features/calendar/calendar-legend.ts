import { Component, computed, inject } from '@angular/core';
import { BOOKED, CHOSEN, Colors, FREE, ON_REQUEST } from './calendar-colors';
import { MonthAhead } from './month-ahead';

interface Entry {
  readonly id: string;
  readonly label: string;
  readonly colors: Colors;
}

const FREE_ENTRY: Entry = { id: 'free', label: 'Free', colors: FREE };
const BOOKED_ENTRY: Entry = { id: 'booked', label: 'Booked', colors: BOOKED };
const CHOSEN_ENTRY: Entry = { id: 'chosen', label: 'Your choice', colors: CHOSEN };
const ON_REQUEST_ENTRY: Entry = {
  id: 'on-request',
  label: 'On request: the week is not confirmed yet',
  colors: ON_REQUEST,
};

// What the colours in the calendar mean.
@Component({
  selector: 'app-calendar-legend',
  template: `
    <ul class="flex flex-wrap gap-x-5 gap-y-2 text-sm" aria-label="Colours in the calendar">
      @for (entry of entries(); track entry.id) {
        <li class="flex items-center gap-2">
          <span class="size-4 rounded-sm" [style.background]="entry.colors.color"></span>
          {{ entry.label }}
        </li>
      }
    </ul>
  `,
})
export class CalendarLegend {
  private readonly month = inject(MonthAhead);

  protected readonly entries = computed<Entry[]>(() => {
    const day = this.month.day();
    if (!day) {
      return [FREE_ENTRY, ON_REQUEST_ENTRY];
    }
    if (!day.isConfirmed) {
      return [ON_REQUEST_ENTRY, CHOSEN_ENTRY];
    }
    const selected = this.month.selected();
    return selected.length
      ? [
          ...selected.map(({ id, name, colors }) => ({ id, label: `Free with ${name}`, colors })),
          BOOKED_ENTRY,
          ON_REQUEST_ENTRY,
          CHOSEN_ENTRY,
        ]
      : [FREE_ENTRY, ON_REQUEST_ENTRY, CHOSEN_ENTRY];
  });
}
