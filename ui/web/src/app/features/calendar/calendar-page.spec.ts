import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, computed, inject, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { HomeOrganization } from '../../core/home-organization';
import { SessionService } from '../../core/session';
import { CalendarPage } from './calendar-page';
import { MonthAhead } from './month-ahead';
import { MonthSwitch, shownMonth } from './month-switch';

// Instead of a library's calendar: the days and times it would draw.
@Component({
  imports: [CalendarPage, MonthSwitch],
  providers: [MonthAhead],
  template: `
    <app-calendar-page>
      <ng-template>
        @if (month.day(); as day) {
          @for (time of day.times; track time.startsAt) {
            <button (click)="month.chooseTime(time.startsAt)">
              {{ time.startsAt.slice(11, 16) }} {{ month.namesOf(time.specialistIds) }}
            </button>
          }
        } @else {
          @if (months().length) {
            <app-month-switch
              [label]="months()[at()][0].date"
              [at]="at()"
              [count]="months().length"
              (move)="at.set($event)"
            />
          }
          @for (day of month.shownDays(); track day.date) {
            <button (click)="month.open(day.date)">{{ day.date }}: {{ day.times.length }}</button>
          }
        }
      </ng-template>
    </app-calendar-page>
  `,
})
class Calendar {
  protected readonly month = inject(MonthAhead);
  // A day each.
  protected readonly months = computed(() => this.month.shownDays().map((day) => [day]));
  protected readonly at = shownMonth(this.month, this.months);
}

describe('CalendarPage', () => {
  const at = (time: string) => `2027-01-04T${time}:00+02:00`;
  const salon = {
    id: 'o1',
    name: 'Salon Ana',
    isActive: true,
    showsServices: true,
    showsSpecialists: true,
  };
  const confirmed = [
    {
      date: '2027-01-04',
      isConfirmed: true,
      times: [
        { startsAt: at('09:00'), specialistIds: ['ana'] },
        { startsAt: at('10:00'), specialistIds: ['ana', 'bogdan'] },
      ],
    },
    { date: '2027-01-05', isConfirmed: true, times: [] },
  ];
  const nobodyNamed = (isConfirmed: boolean) => [
    {
      date: '2027-01-04',
      isConfirmed,
      times: [{ startsAt: at('09:00'), specialistIds: [] }],
    },
  ];

  let backend: HttpTestingController;
  let page: HTMLElement;

  async function open(days: object[], profile: object = salon, query = ''): Promise<void> {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'calendar', component: Calendar },
          { path: 'bookings', children: [] },
        ]),
        {
          provide: SessionService,
          useValue: { signedIn: signal(true), signInUrl: signal('/api/auth/login') },
        },
      ],
    });
    TestBed.inject(HomeOrganization).remember('o1');
    backend = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create(`/calendar${query}`);
    page = harness.routeNativeElement!;
    await answer('/organizations/o1', profile);
    await answer('/organizations/o1/services', [
      { id: 'dye', name: 'Colouring', price: 900, currency: 'MDL', durationMinutes: 90 },
      {
        id: 'cut',
        name: 'Haircut',
        price: 250,
        currency: 'MDL',
        durationMinutes: 30,
        isDefault: true,
      },
    ]);
    await answer('/organizations/o1/specialists', [
      { id: 'ana', name: 'Ana', serviceIds: ['cut', 'dye'] },
      { id: 'bogdan', name: 'Bogdan', serviceIds: ['cut'] },
    ]);
    await answer('/organizations/o1/free-days?serviceId=cut', days);
  }

  async function answer(url: string, body: object): Promise<void> {
    await vi.waitFor(() => backend.expectOne(url).flush(body));
    await settle();
  }

  const settle = () => new Promise((resolve) => setTimeout(resolve));
  const buttons = () => [...page.querySelectorAll('button')].map((item) => item.textContent.trim());

  async function click(name: string): Promise<void> {
    [...page.querySelectorAll('button')]
      .filter((item) => item.textContent.trim() === name)
      .at(-1)!
      .click();
    await settle();
  }

  const booked = () => backend.expectOne('/organizations/o1/bookings').request.body as object;

  afterEach(() => backend.verify());

  it('opens a day of the month and goes back', async () => {
    await open(confirmed);

    await click('2027-01-04: 2');
    expect(page.textContent).toContain('Monday, 4 January 2027');
    expect(buttons()).toContain('10:00 Ana, Bogdan');

    await click('Next day');
    expect(page.textContent).toContain('There are no free times on this day.');

    await click('Back to the month');
    expect(buttons()).toContain('2027-01-04: 2');
  });

  it('goes to the next month, and back to the month of the day that was open', async () => {
    await open(confirmed);
    const shown = () => page.querySelector('app-month-switch h2')?.textContent;

    expect(shown()).toBe('2027-01-04');
    await click('Next month');
    expect(shown()).toBe('2027-01-05');
    await click('Next month');
    expect(shown()).toBe('2027-01-05');

    await click('2027-01-04: 2');
    await click('Back to the month');
    expect(shown()).toBe('2027-01-04');
  });

  it('shows only the times of the specialists that are selected', async () => {
    await open(confirmed);

    await click('Ana');
    expect(buttons()).toContain('2027-01-04: 1');
    await click('Bogdan');
    expect(buttons()).toContain('2027-01-04: 0');
    await click('Ana');
    expect(buttons()).toContain('2027-01-04: 2');
  });

  it('asks with whom only when several are free', async () => {
    await open(confirmed, salon, '?day=2027-01-04');

    await click('09:00 Ana');
    expect(page.textContent).toContain('Haircut with Ana');

    await click('10:00 Ana, Bogdan');
    expect(page.textContent).toContain('With whom?');
    expect(buttons()).not.toContain('Book');
    await click('Bogdan');
    await click('Book');

    expect(booked()).toMatchObject({
      serviceId: 'cut',
      specialistId: 'bogdan',
      startsAt: at('10:00'),
    });
  });

  it('starts over with the specialists of another service', async () => {
    await open(confirmed, salon, '?specialists=bogdan');

    await click('Colouring90 min, 900 MDL');
    await answer('/organizations/o1/free-days?serviceId=dye', confirmed);

    expect(buttons()).toContain('Ana');
    expect(buttons()).not.toContain('Bogdan');
    expect(TestBed.inject(Router).url).not.toContain('specialists');
  });

  it('sends a request in a week that is not confirmed, whoever is selected', async () => {
    await open(nobodyNamed(false), salon, '?day=2027-01-04&specialists=ana');

    expect(page.textContent).toContain('not confirmed yet');
    await click('09:00');
    await click('Send request');

    expect(booked()).toMatchObject({ serviceId: 'cut', specialistId: null });
  });

  it('leaves out what the organization does not show, and books without it', async () => {
    const profile = { ...salon, showsServices: false, showsSpecialists: false };
    await open(nobodyNamed(true), profile, '?day=2027-01-04&service=dye');

    expect(buttons()).not.toContain('Ana');
    expect(buttons().join()).not.toContain('Colouring');
    await click('09:00');
    await click('Book');

    expect(booked()).toMatchObject({ serviceId: 'cut', specialistId: null });
  });

  it('says so when the chosen time is taken', async () => {
    const query = `?day=2027-01-04&startsAt=${encodeURIComponent(at('11:00'))}`;
    await open(confirmed, salon, query);

    expect(page.querySelector('[role=alert]')?.textContent).toContain('not free any more');
    expect(buttons()).not.toContain('Book');
  });
});
