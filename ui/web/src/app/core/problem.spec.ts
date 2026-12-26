import { HttpErrorResponse } from '@angular/common/http';
import { affectedBookings, isWorthRetrying, problemMessage } from './problem';

describe('problem', () => {
  const failure = (status: number, error: unknown = null) =>
    new HttpErrorResponse({ status, error });

  it('shows what the API says about a refused change', () => {
    expect(problemMessage(failure(409, { detail: 'This time was just taken.' }))).toBe(
      'This time was just taken.',
    );
    expect(problemMessage(failure(400, { errors: { name: ['A.'], email: ['B.', 'C.'] } }))).toBe(
      'A. B. C.',
    );
  });

  it('never shows the inside of a server failure', () => {
    expect(problemMessage(failure(500, { detail: 'Npgsql: ...' }))).toBe(
      'Something went wrong. Try again later.',
    );
  });

  it('says so when nothing answered', () => {
    expect(problemMessage(failure(0))).toContain('No connection');
  });

  it('retries only what can succeed unchanged', () => {
    expect([0, 429, 503].every((status) => isWorthRetrying(failure(status)))).toBe(true);
    expect([400, 404, 409].some((status) => isWorthRetrying(failure(status)))).toBe(false);
  });

  it('finds the bookings a change would cancel', () => {
    const bookings = [{ id: '1' }];
    expect(affectedBookings(failure(409, { code: 'Booking.WouldBeCancelled', bookings }))).toBe(
      bookings,
    );
    expect(affectedBookings(failure(409, { code: 'Booking.TimeTaken' }))).toBeNull();
  });

  it('leaves a bug to the console', () => {
    const bug = new TypeError('x is undefined');
    expect(() => problemMessage(bug)).toThrow(bug);
  });
});
