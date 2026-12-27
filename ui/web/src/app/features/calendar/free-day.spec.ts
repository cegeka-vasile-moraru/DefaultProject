import { FreeDay } from '../../core/booking-models';
import { blocksOf, hoursOf } from './free-day';

describe('blocksOf', () => {
  const at = (time: string) => `2027-01-04T${time}:00+02:00`;
  const day = (times: Record<string, string[]>, booked: [string, string, string][] = []) =>
    ({
      date: '2027-01-04',
      isConfirmed: true,
      times: Object.entries(times).map(([time, specialistIds]) => ({
        startsAt: at(time),
        specialistIds,
      })),
      booked: booked.map(([specialistId, from, to]) => ({
        specialistId,
        startsAt: at(from),
        endsAt: at(to),
      })),
    }) satisfies FreeDay;
  const drawn = (shown: FreeDay) =>
    blocksOf(shown).map(
      ({ specialistId, start, end, starts }) =>
        `${specialistId} ${start.slice(11, 16)}-${end.slice(11, 16)}${starts.length ? '' : ' booked'}`,
    );

  it('makes one block of an hour, for each specialist', () => {
    const both = ['ana', 'bogdan'];
    const shown = day({
      '09:00': both,
      '09:15': both,
      '09:30': both,
      '09:45': both,
      '10:00': ['ana'],
    });

    expect(drawn(shown)).toEqual(['ana 09:00-10:00', 'ana 10:00-11:00', 'bogdan 09:00-10:00']);
  });

  it('begins right after a booking', () => {
    const shown = day({ '10:30': ['ana'], '10:45': ['ana'] }, [['ana', '10:00', '10:30']]);

    expect(drawn(shown)).toEqual(['ana 10:30-11:00', 'ana 10:00-10:30 booked']);
  });

  it('leaves room for a booking in the middle, but not for that of another specialist', () => {
    const shown = day({ '10:00': ['ana'], '10:45': ['ana'] }, [
      ['ana', '10:15', '10:45'],
      ['bogdan', '10:00', '11:00'],
    ]);

    expect(drawn(shown)).toEqual([
      'ana 10:00-10:15',
      'ana 10:45-11:00',
      'ana 10:15-10:45 booked',
      'bogdan 10:00-11:00 booked',
    ]);
  });

  it('names nobody where nobody can be chosen', () => {
    expect(drawn(day({ '09:00': [], '09:15': [] }))).toEqual(['null 09:00-10:00']);
  });

  it('shows whole hours around everything, also bookings', () => {
    expect(hoursOf(day({ '10:30': ['ana'] }, [['ana', '08:15', '08:45']]))).toEqual({
      from: 8,
      to: 11,
    });
    expect(hoursOf(day({}, [['ana', '16:00', '17:30']]))).toEqual({ from: 16, to: 18 });
  });
});
