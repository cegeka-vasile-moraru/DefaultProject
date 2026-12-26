import { FreeDay } from '../../core/booking-models';
import { timeOf } from '../../core/dates';

export const SLOT_MINUTES = 15;

// What a day says in the month.
export const summaryOf = (day: FreeDay) =>
  `${day.times.length} ${day.isConfirmed ? 'free' : 'on request'}`;

// The whole hours a day's calendar has to show, from the first free time to the end of the last one.
export function hoursOf(day: FreeDay): { from: number; to: number } {
  const hours = day.times.map((time) => Number(timeOf(time.startsAt).slice(0, 2)));
  return { from: Math.min(...hours), to: Math.max(...hours) + 1 };
}

// Where a free time's own block ends in the calendar: a Service lasts longer, but then the blocks would overlap.
export function slotEnd(startsAt: string): string {
  const end = new Date(`${localTime(startsAt)}Z`).getTime() + SLOT_MINUTES * 60 * 1000;
  return new Date(end).toISOString().slice(0, 19);
}

// Without the offset, so no calendar moves it to the browser's own time zone.
export const localTime = (startsAt: string) => startsAt.slice(0, 19);
