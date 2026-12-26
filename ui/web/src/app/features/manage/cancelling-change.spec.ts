import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Confirmation, Question } from '../../shared/components/confirm-dialog';
import { CancellingChange } from './cancelling-change';

describe('CancellingChange', () => {
  const wouldCancel = new HttpErrorResponse({
    status: 409,
    error: {
      code: 'Booking.WouldBeCancelled',
      bookings: [
        {
          startsAt: '2027-01-04T10:00:00+02:00',
          serviceName: 'Haircut',
          specialistName: 'Ana',
        },
      ],
    },
  });

  function setUp(isSure: boolean) {
    const ask = vi.fn<(question: Question) => Promise<boolean>>().mockResolvedValue(isSure);
    TestBed.configureTestingModule({
      providers: [{ provide: Confirmation, useValue: { ask } }],
    });
    const change = vi.fn((cancelBookings: boolean) =>
      cancelBookings ? Promise.resolve() : Promise.reject(wouldCancel),
    );
    return { ask, change, cancellingChange: TestBed.inject(CancellingChange) };
  }

  it('asks nothing when no booking is affected', async () => {
    const { ask, cancellingChange } = setUp(true);

    expect(await cancellingChange.run(() => Promise.resolve())).toBe(true);
    expect(ask).not.toHaveBeenCalled();
  });

  it('shows the bookings before it cancels them', async () => {
    const { ask, change, cancellingChange } = setUp(true);

    expect(await cancellingChange.run(change)).toBe(true);
    expect(ask.mock.calls[0][0].lines).toEqual(['Mon 4 Jan, 10:00: Haircut with Ana']);
    expect(change.mock.calls).toEqual([[false], [true]]);
  });

  it('cancels nothing when the user goes back', async () => {
    const { change, cancellingChange } = setUp(false);

    expect(await cancellingChange.run(change)).toBe(false);
    expect(change.mock.calls).toEqual([[false]]);
  });

  it('passes on any other refusal', async () => {
    const { cancellingChange } = setUp(true);
    const refused = new HttpErrorResponse({ status: 409, error: { code: 'WorkWeek.Over' } });

    await expect(cancellingChange.run(() => Promise.reject(refused))).rejects.toBe(refused);
  });
});
