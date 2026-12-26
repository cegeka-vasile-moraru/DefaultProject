import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import Bookings from './bookings';

describe('Bookings', () => {
  it('lets the customer cancel only what is still to come', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    const fixture = TestBed.createComponent(Bookings);
    fixture.detectChanges();
    const booking = { organizationId: 'o1', organizationName: 'Salon Ana', price: 1, currency: '' };
    const [past, future] = ['2020-01-06T10:00:00+02:00', '2999-01-07T10:00:00+02:00'];
    TestBed.inject(HttpTestingController)
      .expectOne('/bookings')
      .flush([
        {
          ...booking,
          id: '1',
          serviceName: 'Past',
          status: 'Confirmed',
          startsAt: past,
          endsAt: past,
        },
        {
          ...booking,
          id: '2',
          serviceName: 'Next',
          status: 'Requested',
          startsAt: future,
          endsAt: future,
        },
        {
          ...booking,
          id: '3',
          serviceName: 'Off',
          status: 'Cancelled',
          startsAt: future,
          endsAt: future,
        },
      ]);
    await fixture.whenStable();

    const rows = [...(fixture.nativeElement as HTMLElement).querySelectorAll('li')];
    const cancellable = rows.filter((row) => row.querySelector('button'));
    expect(rows).toHaveLength(3);
    expect(cancellable.map((row) => row.textContent)).toEqual([expect.stringContaining('Next')]);
  });
});
