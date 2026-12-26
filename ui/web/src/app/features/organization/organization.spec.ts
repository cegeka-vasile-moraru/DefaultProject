import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { addWeeks, daysOf, today, weekOf } from '../../core/dates';
import { HomeOrganization } from '../../core/home-organization';
import { SessionService } from '../../core/session';
import Organization from './organization';

describe('Organization', () => {
  const week = addWeeks(weekOf(today()), 1);
  const startsAt = `${daysOf(week)[1]}T10:00:00+02:00`;
  const freeTimes = `/organizations/o1/weeks/${week}/free-times?serviceId=s1`;

  const salon = {
    id: 'o1',
    name: 'Salon Ana',
    isActive: true,
    showsServices: true,
    showsSpecialists: true,
  };

  let backend: HttpTestingController;
  let page: HTMLElement;

  async function navigate(query: Record<string, string>, signedIn = true): Promise<void> {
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
      `/organizations/o1?${new URLSearchParams({ week, ...query })}`,
    );
    page = harness.routeNativeElement!;
  }

  async function open(
    query: Record<string, string>,
    signedIn = true,
    profile: object = salon,
  ): Promise<void> {
    await navigate({ serviceId: 's1', ...query }, signedIn);
    await answer('/organizations/o1', profile);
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

  beforeEach(() => localStorage.clear());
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

  it('opens on the times of a default service', async () => {
    await navigate({});
    await answer('/organizations/o1', salon);
    await answer('/organizations/o1/services', [
      { id: 's2', name: 'Colouring', price: 900, currency: 'MDL', durationMinutes: 90 },
      {
        id: 's1',
        name: 'Haircut',
        price: 250,
        currency: 'MDL',
        durationMinutes: 30,
        isDefault: true,
      },
    ]);
    await answer('/organizations/o1/specialists', []);
    await answer(freeTimes, { week, isConfirmed: false, times: [startsAt] });

    button('10:00')!.click();
    await settle();

    expect(TestBed.inject(Router).url).toContain('serviceId=s1');
    button('Send request')!.click();
    const { body } = backend.expectOne('/organizations/o1/bookings').request;
    expect(body).toMatchObject({ serviceId: 's1', startsAt });
  });

  it('books whoever is free where specialists are not shown', async () => {
    await open({ startsAt }, true, { ...salon, showsSpecialists: false });
    await answer(freeTimes, { week, isConfirmed: true, times: [startsAt] });

    expect(button('Ana')).toBeUndefined();
    button('Book')!.click();

    const { body } = backend.expectOne('/organizations/o1/bookings').request;
    expect(body).toMatchObject({ serviceId: 's1', specialistId: null, startsAt });
  });

  it('books the default service where services are not shown, whatever the address asks for', async () => {
    await open({ serviceId: 's9', startsAt }, true, { ...salon, showsServices: false });
    await answer(freeTimes, { week, isConfirmed: false, times: [startsAt] });

    expect(page.textContent).not.toContain('Service');
    button('Send request')!.click();

    const { body } = backend.expectOne('/organizations/o1/bookings').request;
    expect(body).toMatchObject({ serviceId: 's1', startsAt });
  });

  it('becomes the home of this browser', async () => {
    await open({});
    await answer(freeTimes, { week, isConfirmed: false, times: [] });

    expect(TestBed.inject(HomeOrganization).id()).toBe('o1');
  });

  it('is no longer the home once it takes no bookings', async () => {
    localStorage.setItem('booking.homeOrganizationId', 'o1');
    await navigate({});
    await answer('/organizations/o1', { id: 'o1', name: 'Salon Ana', isActive: false });
    await answer('/organizations/o1/services', []);
    await answer('/organizations/o1/specialists', []);

    expect(TestBed.inject(HomeOrganization).id()).toBeNull();
  });

  it('is no longer the home once it does not exist, which leaves another one alone', async () => {
    localStorage.setItem('booking.homeOrganizationId', 'o1');
    await navigate({});
    const gone = { status: 404, statusText: 'Not Found' };
    for (const url of ['', '/services', '/specialists']) {
      backend.expectOne(`/organizations/o1${url}`).flush({}, gone);
    }
    await settle();

    const home = TestBed.inject(HomeOrganization);
    expect(home.id()).toBeNull();
    home.remember('o2');
    home.forget('o1');
    expect(home.id()).toBe('o2');
  });

  it('asks a visitor to sign in first', async () => {
    await open({ startsAt }, false);
    await answer(freeTimes, { week, isConfirmed: false, times: [startsAt] });

    expect(page.querySelector('a[href="/api/auth/login"]')?.textContent).toContain('Sign in');
    expect(button('Send request')).toBeUndefined();
  });
});
