import { HttpErrorResponse } from '@angular/common/http';
import { Booking } from './booking-models';

// The API's ProblemDetails. A 400 lists its messages under errors, a change that would cancel Bookings lists those.
interface Problem {
  readonly detail?: string;
  readonly code?: string;
  readonly errors?: Record<string, string[]>;
  readonly bookings?: readonly Booking[];
}

export function problemMessage(error: unknown): string {
  const { status } = asHttpError(error);
  const { detail, errors } = problemOf(error);
  if (errors) {
    return Object.values(errors).flat().join(' ');
  }
  if (detail && status < 500) {
    return detail;
  }
  switch (status) {
    case 0:
      return 'No connection. Check your network and try again.';
    case 401:
      return 'Sign in to do this.';
    case 404:
      return 'This does not exist, or not any more.';
    case 429:
      return 'Too many requests. Wait a minute and try again.';
    default:
      return 'Something went wrong. Try again later.';
  }
}

// Whether the same call can succeed later without changing anything.
export function isWorthRetrying(error: unknown): boolean {
  const { status } = asHttpError(error);
  return status === 0 || status === 429 || status >= 500;
}

export function affectedBookings(error: unknown): readonly Booking[] | null {
  const { code, bookings } = problemOf(error);
  return code === 'Booking.WouldBeCancelled' && bookings ? bookings : null;
}

function problemOf(error: unknown): Problem {
  const body: unknown = asHttpError(error).error;
  return typeof body === 'object' && body !== null ? body : {};
}

// Anything else is a bug in the app: it belongs in the console, not in a message to the user.
function asHttpError(error: unknown): HttpErrorResponse {
  if (error instanceof HttpErrorResponse) {
    return error;
  }
  throw error;
}
