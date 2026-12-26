import { Component, Signal, WritableSignal, effect, input, output, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { FreeDay } from '../../core/booking-models';
import { MonthAhead } from './month-ahead';

@Component({
  selector: 'app-month-switch',
  imports: [MatButton],
  host: { class: 'mb-4 flex flex-wrap items-center gap-3' },
  template: `
    <button matButton="outlined" [disabled]="at() === 0" (click)="move.emit(at() - 1)">
      Previous month
    </button>
    <button matButton="outlined" [disabled]="at() >= count() - 1" (click)="move.emit(at() + 1)">
      Next month
    </button>
    <h2 class="text-xl" aria-live="polite">{{ label() }}</h2>
  `,
})
export class MonthSwitch {
  readonly label = input.required<string>();
  // Which of the months is shown, from 0.
  readonly at = input.required<number>();
  readonly count = input.required<number>();
  readonly move = output<number>();
}

// Which of the months a calendar shows: the one of the day that was open last, or where the buttons went.
export function shownMonth(
  month: MonthAhead,
  months: Signal<readonly (readonly FreeDay[])[]>,
): WritableSignal<number> {
  const at = signal(0);
  // Not a linkedSignal: nothing reads the month while a day is open, so that would miss the day.
  effect(() => {
    const open = month.day()?.date;
    const opened = months().findIndex((days) => days.some(({ date }) => date === open));
    if (opened >= 0) {
      at.set(opened);
    }
  });
  return at;
}
