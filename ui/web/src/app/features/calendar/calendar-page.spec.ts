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
              {{ time.startsAt.slice(11, 16) }} {{ time.specialistIds.join(', ') }}
            </button>
          }
          @for (block of month.blocks(); track block.id) {
            <i>{{ block.toolTip }}</i>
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
        { startsAt: at('10:30'), specialistIds: ['ana'] },
      ],
      booked: [{ startsAt: at('09:30'), endsAt: at('10:00'), specialistId: 'bogdan' }],
    },
    { date: '2027-01-05', isConfirmed: true, times: [], booked: [] },
  ];
  const nobodyNamed = (isConfirmed: boolean) => [
    {
      date: '2027-01-04',
      isConfirmed,
      times: [{ startsAt: at('09:00'), specialistIds: [] }],
      booked: [],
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

  // The buttons that are chosen, and those that come with them.
  const pressed = (state: 'true' | 'mixed') =>
    [...page.querySelectorAll(`app-choice-button [aria-pressed=${state}] span:first-child`)].map(
      (item) => item.textContent,
    );

  const booked = () => backend.expectOne('/organizations/o1/bookings').request.body as object;

  afterEach(() => backend.verify());

  it('opens a day of the month and goes back', async () => {
    await open(confirmed);

    await click('2027-01-04: 3');
    expect(page.textContent).toContain('Monday, 4 January 2027');
    expect(buttons()).toContain('10:00 ana, bogdan');

    await click('Next day');
    expect(page.textContent).toContain('There are no free times on this day.');

    await click('Back to the month');
    expect(buttons()).toContain('2027-01-04: 3');
  });

  it('goes to the next month, and back to the month of the day that was open', async () => {
    await open(confirmed);
    const shown = () => page.querySelector('app-month-switch h2')?.textContent;

    expect(shown()).toBe('2027-01-04');
    await click('Next month');
    expect(shown()).toBe('2027-01-05');
    await click('Next month');
    expect(shown()).toBe('2027-01-05');

    await click('2027-01-04: 3');
    await click('Back to the month');
    expect(shown()).toBe('2027-01-04');
  });

  it('includes everybody who performs the service, until some of them are chosen', async () => {
    await open(confirmed);
    expect(pressed('mixed')).toEqual(['Haircut', 'Ana', 'Bogdan']);

    await click('Haircut30 min, 250 MDL');
    expect(pressed('true')).toEqual(['Haircut']);
    expect(pressed('mixed')).toEqual(['Ana', 'Bogdan']);

    await click('Bogdan');
    expect(pressed('true')).toEqual(['Haircut', 'Bogdan']);
    expect(pressed('mixed')).toEqual([]);
    expect(buttons()).toContain('2027-01-04: 1');

    await click('Bogdan');
    await click('Haircut30 min, 250 MDL');
    expect(pressed('true')).toEqual([]);
    expect(buttons()).toContain('2027-01-04: 3');
  });

  it('includes everything a chosen specialist performs, and asks which service when several fit', async () => {
    await open(confirmed, salon, '?day=2027-01-04');

    await click('Ana');
    // Colouring takes longer, so it does not fit at 10:30.
    const forColouring = [{ ...confirmed[0], times: confirmed[0].times.slice(0, 2) }];
    await answer('/organizations/o1/free-days?serviceId=dye', forColouring);
    await answer('/organizations/o1/free-days?serviceId=cut', confirmed);
    expect(pressed('true')).toEqual(['Ana']);
    expect(pressed('mixed')).toEqual(['Colouring', 'Haircut']);

    await click('10:30 ana');
    expect(page.textContent).toContain('Haircut with Ana');

    await click('10:00 ana');
    expect(page.textContent).toContain('Which service?');
    expect(buttons()).not.toContain('Book');
    await click('Colouring90 min, 900 MDL');
    await click('Book');

    expect(booked()).toMatchObject({
      serviceId: 'dye',
      specialistId: 'ana',
      startsAt: at('10:00'),
    });
  });

  it('takes every choice back at once', async () => {
    await open(confirmed, salon, '?service=cut&specialists=bogdan');
    expect(pressed('true')).toEqual(['Haircut', 'Bogdan']);

    await click('Reset');

    expect(pressed('true')).toEqual([]);
    expect(buttons()).not.toContain('Reset');
    expect(TestBed.inject(Router).url).toBe('/calendar');
  });

  it('moves the chosen time by half an hour while the specialist is free', async () => {
    await open(confirmed, salon, '?day=2027-01-04&specialists=ana&service=cut');

    await click('10:00 ana');
    await click('+30 min');
    expect(page.querySelector('app-booking-bar')?.textContent).toContain('10:30');
    const more = [...page.querySelectorAll('button')].find((item) =>
      item.textContent.includes('+30 min'),
    );
    expect(more?.disabled).toBe(true);
    await click('Book');

    expect(booked()).toMatchObject({ specialistId: 'ana', startsAt: at('10:30') });
  });

  it('shows what is booked, and explains the colours', async () => {
    await open(confirmed, salon, '?day=2027-01-04');

    const blocks = [...page.querySelectorAll('i')].map((item) => item.textContent);
    expect(blocks).toContain('Booked, Bogdan');
    const legend = page.querySelector('app-calendar-legend')?.textContent;
    expect(legend).toContain('Free with Ana');
    expect(legend).toContain('Booked');
    expect(legend).toContain('not confirmed yet');
  });

  it('asks with whom only when several are free', async () => {
    await open(confirmed, salon, '?day=2027-01-04');

    await click('09:00 ana');
    expect(page.textContent).toContain('Haircut with Ana');

    await click('10:00 ana, bogdan');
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
    await open(confirmed, salon, '?service=cut&specialists=bogdan');

    await click('Colouring90 min, 900 MDL');
    await answer('/organizations/o1/free-days?serviceId=dye', confirmed);

    expect(buttons()).toContain('Ana');
    expect(buttons()).not.toContain('Bogdan');
    expect(TestBed.inject(Router).url).not.toContain('specialists');
  });

  it('sends a request in a week that is not confirmed, whoever is selected', async () => {
    await open(nobodyNamed(false), salon, '?day=2027-01-04&service=cut&specialists=ana');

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
