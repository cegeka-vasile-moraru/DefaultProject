import { FreeDay } from '../../core/booking-models';
import { dateOf, timeOf } from '../../core/dates';

const MINUTE = 60 * 1000;
const STEP = 15 * MINUTE;

// In pixels: a quarter of it still has room for its time.
export const HOUR_HEIGHT = 80;

// What a day's calendar draws: when a Specialist can be booked within one hour, or a time that is taken.
export interface DayBlock {
  // Null where nobody can be chosen.
  readonly specialistId: string | null;
  // Without the offset, so no calendar moves it to the browser's own time zone.
  readonly start: string;
  readonly end: string;
  // The possible starts in it, of which the first is offered. None when it is taken.
  readonly starts: readonly string[];
}

// What a day says in the month.
export const summaryOf = (day: FreeDay) =>
  `${day.times.length} ${day.isConfirmed ? 'free' : 'on request'}`;

// The whole hours a day's calendar has to show.
export function hoursOf(day: FreeDay): { from: number; to: number } {
  const starts = [...day.times, ...day.booked].map(({ startsAt }) => hourOf(startsAt));
  const ends = [
    ...day.times.map(({ startsAt }) => hourOf(startsAt) + 1),
    ...day.booked.map(({ endsAt }) =>
      dateOf(endsAt) > day.date ? 24 : Math.ceil(minutesOf(endsAt) / 60),
    ),
  ];
  return { from: Math.min(...starts), to: Math.max(...ends) };
}

// A block for every hour with a free start. In an hour that is partly taken it begins right after the Booking, and there
// is one on each side of a Booking in the middle.
export function blocksOf(day: FreeDay): DayBlock[] {
  const named = [...new Set(day.times.flatMap(({ specialistIds }) => specialistIds))];
  const free = [
    ...named.flatMap((id) =>
      freeBlocks(
        id,
        day.times.filter(({ specialistIds }) => specialistIds.includes(id)),
        day.booked.filter(({ specialistId }) => specialistId === id),
      ),
    ),
    ...freeBlocks(
      null,
      day.times.filter(({ specialistIds }) => !specialistIds.length),
      [],
    ),
  ];
  const booked = day.booked.map(({ specialistId, startsAt, endsAt }) => ({
    specialistId,
    start: localTime(startsAt),
    end: localTime(endsAt),
    starts: [],
  }));
  return [...free, ...booked];
}

interface Start {
  readonly startsAt: string;
}

function freeBlocks(
  specialistId: string | null,
  times: readonly Start[],
  booked: readonly Start[],
): DayBlock[] {
  const runs = runsOf(times.map(({ startsAt }) => startsAt));
  const next = [...booked.map(({ startsAt }) => startsAt), ...runs.map(([first]) => first)].map(
    (time) => Date.parse(time),
  );
  return runs.map((starts) => {
    const start = Date.parse(starts[0]);
    const nextHour = start + (60 - (minutesOf(starts[0]) % 60)) * MINUTE;
    const end = Math.min(nextHour, ...next.filter((time) => time > start));
    return {
      specialistId,
      start: localTime(starts[0]),
      end: later(starts[0], end - start),
      starts,
    };
  });
}

// The starts that follow each other without a gap, within one hour.
function runsOf(starts: readonly string[]): string[][] {
  const runs: string[][] = [];
  for (const start of starts) {
    const run = runs.at(-1);
    const last = run?.at(-1);
    const follows =
      last && hourOf(last) === hourOf(start) && Date.parse(start) - Date.parse(last) === STEP;
    if (run && follows) {
      run.push(start);
    } else {
      runs.push([start]);
    }
  }
  return runs;
}

const localTime = (time: string) => time.slice(0, 19);

const later = (time: string, milliseconds: number) =>
  localTime(new Date(Date.parse(`${localTime(time)}Z`) + milliseconds).toISOString());

const hourOf = (time: string) => Math.floor(minutesOf(time) / 60);

function minutesOf(time: string): number {
  const [hours, minutes] = timeOf(time).split(':').map(Number);
  return hours * 60 + minutes;
}
