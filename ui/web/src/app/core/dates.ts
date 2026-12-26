// Dates are 'YYYY-MM-DD' and weeks 'YYYY-Www', as the API writes them. The API sends times in the Organization's own
// zone ('2027-01-04T10:00:00+02:00'), so they are cut from the text: a Date would turn them into the browser's zone.
const DAY = 24 * 60 * 60 * 1000;

const LONG_DAY = format({ weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
const SHORT_DAY = format({ weekday: 'short', day: 'numeric', month: 'short' });
const RANGE = format({ day: 'numeric', month: 'long', year: 'numeric' });

export const dateOf = (time: string) => time.slice(0, 10);
export const timeOf = (time: string) => time.slice(11, 16);
export const longDay = (date: string) => LONG_DAY.format(parse(date));
export const shortDay = (date: string) => SHORT_DAY.format(parse(date));

export function addDays(date: string, days: number): string {
  return new Date(parse(date).getTime() + days * DAY).toISOString().slice(0, 10);
}

export function today(): string {
  const now = new Date();
  return new Date(Date.UTC(now.getFullYear(), now.getMonth(), now.getDate()))
    .toISOString()
    .slice(0, 10);
}

// The ISO week, Monday to Sunday. Its year is the one its Thursday is in: 2027-01-01 is in 2026-W53.
export function weekOf(date: string): string {
  const thursday = addDays(date, 3 - weekday(date));
  const year = thursday.slice(0, 4);
  const days = (parse(thursday).getTime() - parse(`${year}-01-01`).getTime()) / DAY;
  return `${year}-W${String(Math.floor(days / 7) + 1).padStart(2, '0')}`;
}

export function mondayOf(week: string): string {
  const inFirstWeek = `${week.slice(0, 4)}-01-04`;
  return addDays(inFirstWeek, (Number(week.slice(6)) - 1) * 7 - weekday(inFirstWeek));
}

export const addWeeks = (week: string, weeks: number) => weekOf(addDays(mondayOf(week), weeks * 7));

export const daysOf = (week: string) =>
  Array.from({ length: 7 }, (_, day) => addDays(mondayOf(week), day));

export const rangeLabel = (first: string, last: string) =>
  RANGE.formatRange(parse(first), parse(last));

export const weekLabel = (week: string) => rangeLabel(mondayOf(week), addDays(mondayOf(week), 6));

// The week in an address, which can be missing or mistyped.
export function weekFrom(text: string | undefined): string {
  return text && /^20\d\d-W\d\d$/.test(text) && weekOf(mondayOf(text)) === text
    ? text
    : weekOf(today());
}

function weekday(date: string): number {
  return (parse(date).getUTCDay() + 6) % 7;
}

function parse(date: string): Date {
  return new Date(`${date}T00:00:00Z`);
}

function format(options: Intl.DateTimeFormatOptions): Intl.DateTimeFormat {
  return new Intl.DateTimeFormat('en-GB', { ...options, timeZone: 'UTC' });
}
