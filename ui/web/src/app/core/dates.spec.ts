import {
  addWeeks,
  dateOf,
  daysOf,
  mondayOf,
  timeOf,
  today,
  weekFrom,
  weekLabel,
  weekOf,
} from './dates';

describe('dates', () => {
  it.each([
    ['2026-12-28', '2026-W53'],
    ['2027-01-03', '2026-W53'],
    ['2027-01-04', '2027-W01'],
    ['2024-12-30', '2025-W01'],
    ['2026-01-01', '2026-W01'],
  ])('puts %s in %s', (date, week) => {
    expect(weekOf(date)).toBe(week);
  });

  it('finds the days of a week', () => {
    expect(mondayOf('2026-W53')).toBe('2026-12-28');
    expect(daysOf('2027-W01')).toEqual([
      '2027-01-04',
      '2027-01-05',
      '2027-01-06',
      '2027-01-07',
      '2027-01-08',
      '2027-01-09',
      '2027-01-10',
    ]);
    expect(weekLabel('2026-W53')).toMatch(/28 December 2026.*3 January 2027/);
  });

  it('counts weeks over a new year', () => {
    expect(addWeeks('2026-W53', 1)).toBe('2027-W01');
    expect(addWeeks('2027-W01', -1)).toBe('2026-W53');
  });

  it('keeps the time of the organization, whatever the zone of the browser', () => {
    expect(dateOf('2027-01-04T00:30:00+02:00')).toBe('2027-01-04');
    expect(timeOf('2027-01-04T00:30:00+02:00')).toBe('00:30');
  });

  it.each([undefined, '', 'next', '2027-W53', '2027-W00'])('takes %s as this week', (text) => {
    expect(weekFrom(text)).toBe(weekOf(today()));
  });
});
