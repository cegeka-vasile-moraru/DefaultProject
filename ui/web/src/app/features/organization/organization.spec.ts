import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { addWeeks, daysOf, today, weekOf } from '../../core/dates';
import { SessionService } from '../../core/session';
import Organization from './organization';

describe('Organization', () => {
  const week = addWeeks(weekOf(today()), 1);
  const startsAt = `${daysOf(week)[1]}T10:00:00+02:00`;
  const freeTimes = `/organizations/o1/weeks/${week}/free-times?serviceId=s1`;

  let backend: HttpTestingController;
  let page: HTMLElement;

  async function open(query: Record<string, string>, signedIn = true): Promise<void> {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(
          [
            { path: 'organizations/:organizationId', component: Organization },
            { path: 'bookings', children: [] },
          ],
          withComponentInputBinding(),
        ),
        {
          provide: SessionService,
          useValue: { signedIn: signal(signedIn), signInUrl: signal('/api/auth/login') },
        },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create(
      `/organizations/o1?${new URLSearchParams({ week, serviceId: 's1', ...query })}`,
    );
    page = harness.routeNativeElement!;
    await answer('/organizations/o1', { id: 'o1', name: 'Salon Ana', isActive: true });
    await answer('/organizations/o1/services', [
      { id: 's1', name: 'Haircut', price: 250, currency: 'MDL', durationMinutes: 30 },
    ]);
    await answer('/organizations/o1/specialists', [
      { id: 'ana', name: 'Ana', serviceIds: ['s1'] },
      { id: 'ion', name: 'Ion', serviceIds: ['s2'] },
    ]);
  }

  async function answer(url: string, body: object): Promise<void> {
    await vi.waitFor(() => backend.expectOne(url).flush(body));
    await settle();
  }

  // whenStable() would wait for the calls that are still open.
  const settle = () => new Promise((resolve) => setTimeout(resolve));
  const button = (name: string) =>
    [...page.querySelectorAll('button')].find((item) => item.textContent.trim() === name);

  afterEach(() => backend.verify());

  it('books the chosen specialist in a confirmed week', async () => {
    await open({ specialistId: 'ana', startsAt });
    await answer(freeTimes, { week, isConfirmed: true, times: [startsAt] });
    await answer(`${freeTimes}&specialistId=ana`, { week, isConfirmed: true, times: [startsAt] });

    expect(page.textContent).toContain('Haircut with Ana');
    button('Book')!.click();

    const { body, method } = backend.expectOne('/organizations/o1/bookings').request;
    expect(method).toBe('POST');
    expect(body).toMatchObject({ serviceId: 's1', specialistId: 'ana', startsAt });
  });

  it('offers only the specialists who perform the service, and no time before one is chosen', async () => {
    await open({});
    await answer(freeTimes, { week, isConfirmed: true, times: [startsAt] });

    expect(button('Ana')).toBeDefined();
    expect(button('Ion')).toBeUndefined();
    expect(button('10:00')).toBeUndefined();
  });

  it('sends a request without a specialist when the week is not confirmed', async () => {
    await open({ specialistId: 'ana', startsAt });
    await answer(freeTimes, { week, isConfirmed: false, times: [startsAt] });

    expect(button('Ana')).toBeUndefined();
    button('Send request')!.click();

    const { body } = backend.expectOne('/organizations/o1/bookings').request;
    expect(body).toMatchObject({ serviceId: 's1', specialistId: null, startsAt });
  });

  it('says so when the chosen time is taken, and does not offer to book it', async () => {
    await open({ specialistId: 'ana', startsAt });
    await answer(freeTimes, { week, isConfirmed: true, times: [] });
    await answer(`${freeTimes}&specialistId=ana`, { week, isConfirmed: true, times: [] });

    expect(page.querySelector('[role=alert]')?.textContent).toContain('not free any more');
    expect(button('Book')).toBeUndefined();
  });

  it('asks a visitor to sign in first', async () => {
    await open({ startsAt }, false);
    await answer(freeTimes, { week, isConfirmed: false, times: [startsAt] });

    expect(page.querySelector('a[href="/api/auth/login"]')?.textContent).toContain('Sign in');
    expect(button('Send request')).toBeUndefined();
  });
});
