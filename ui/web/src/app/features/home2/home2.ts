import { Component, ViewEncapsulation, computed, inject, linkedSignal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { DayPilot, DayPilotModule } from '@daypilot/daypilot-lite-angular';
import { colorsOf } from '../calendar/calendar-colors';
import { CalendarPage } from '../calendar/calendar-page';
import { SLOT_MINUTES, hoursOf, localTime, slotEnd, summaryOf } from '../calendar/free-day';
import { MonthAhead } from '../calendar/month-ahead';

// The column of the times at which nobody can be chosen.
const ANYONE = 'anyone';

const READ_ONLY = {
  locale: 'en-gb',
  eventMoveHandling: 'Disabled',
  eventResizeHandling: 'Disabled',
  eventDeleteHandling: 'Disabled',
} as const;

const MONTH = new Intl.DateTimeFormat('en-GB', { month: 'long', year: 'numeric', timeZone: 'UTC' });

@Component({
  selector: 'app-home2',
  imports: [CalendarPage, DayPilotModule, MatButton],
  providers: [MonthAhead],
  // The calendar's own elements are not this component's, so its styles have to be global.
  encapsulation: ViewEncapsulation.None,
  styleUrl: './home2.css',
  template: `
    <app-calendar-page>
      <ng-template>
        @if (dayConfig(); as config) {
          <daypilot-calendar [config]="config" [events]="times()" />
        } @else if (monthConfig(); as config) {
          <div class="mb-4 flex flex-wrap items-center gap-3">
            <button
              matButton="outlined"
              [disabled]="shownMonth() === months()[0]"
              (click)="shownMonth.set(months()[0])"
            >
              Previous month
            </button>
            <button
              matButton="outlined"
              [disabled]="shownMonth() === months().at(-1)"
              (click)="shownMonth.set(months().at(-1)!)"
            >
              Next month
            </button>
            <h2 class="text-xl" aria-live="polite">{{ monthLabel() }}</h2>
          </div>
          <daypilot-month [config]="config" [events]="days()" />
        }
      </ng-template>
    </app-calendar-page>
  `,
})
export default class Home2 {
  protected readonly month = inject(MonthAhead);

  // The free edition draws whole calendar months only, and a month ahead is nearly always in two.
  protected readonly months = computed(() => [
    ...new Set(this.month.shownDays().map((day) => day.date.slice(0, 7))),
  ]);
  protected readonly shownMonth = linkedSignal<string[], string>({
    source: this.months,
    computation: (months, previous) =>
      previous && months.includes(previous.value) ? previous.value : months[0],
  });
  protected readonly monthLabel = computed(() =>
    MONTH.format(new Date(`${this.shownMonth()}-01T00:00:00Z`)),
  );

  protected readonly monthConfig = computed<DayPilot.MonthConfig | null>(() => {
    const dates = this.month.shownDays().map((day) => day.date);
    if (this.month.day() || !dates.length) {
      return null;
    }
    const open = (start: DayPilot.Date) => {
      const date = start.toString('yyyy-MM-dd');
      if (dates.includes(date)) {
        this.month.open(date);
      }
    };
    return {
      ...READ_ONLY,
      startDate: `${this.shownMonth()}-01`,
      weekStarts: 1,
      eventBarVisible: false,
      onBeforeHeaderRender: ({ header }) => {
        header.html = header.html.slice(0, 3);
      },
      onBeforeCellRender: ({ cell }) => {
        if (!dates.includes(cell.start.toString('yyyy-MM-dd'))) {
          cell.properties.backColor = 'var(--mat-sys-surface-container)';
        }
      },
      onTimeRangeSelected: ({ start }) => open(start),
      onEventClick: ({ e }) => open(e.start()),
    };
  });
  protected readonly days = computed<DayPilot.EventData[]>(() =>
    this.month
      .shownDays()
      .filter((day) => day.times.length)
      .map((day) => ({
        id: day.date,
        text: summaryOf(day),
        start: day.date,
        end: day.date,
        ...dayPilotColors(colorsOf(day)),
      })),
  );

  protected readonly dayConfig = computed<DayPilot.CalendarConfig | null>(() => {
    const day = this.month.day();
    if (!day?.times.length) {
      return null;
    }
    const { from, to } = hoursOf(day);
    const columns = this.month
      .selected()
      .filter(({ id }) => day.times.some((time) => time.specialistIds.includes(id)));
    return {
      ...READ_ONLY,
      viewType: 'Resources',
      columns: columns.length ? columns : [{ id: ANYONE, name: 'Free times' }],
      startDate: day.date,
      timeFormat: 'Clock24Hours',
      cellDuration: SLOT_MINUTES,
      businessBeginsHour: from,
      businessEndsHour: to,
      heightSpec: 'BusinessHoursNoScroll',
      durationBarVisible: false,
      timeRangeSelectedHandling: 'Disabled',
      onEventClick: ({ e }) => {
        const { startsAt, specialistId } = e.data.tags as {
          startsAt: string;
          specialistId: string;
        };
        this.month.chooseTime(startsAt, specialistId === ANYONE ? null : specialistId);
      },
    };
  });
  protected readonly times = computed<DayPilot.EventData[]>(() => {
    const day = this.month.day();
    const [chosen, specialist] = [this.month.time(), this.month.specialist()];
    return (day?.times ?? []).flatMap(({ startsAt, specialistIds }) =>
      (specialistIds.length ? specialistIds : [ANYONE]).map((specialistId) => ({
        id: `${startsAt} ${specialistId}`,
        text: startsAt.slice(11, 16),
        start: localTime(startsAt),
        end: slotEnd(startsAt),
        resource: specialistId,
        tags: { startsAt, specialistId },
        ...dayPilotColors(
          colorsOf(
            day!,
            startsAt === chosen?.startsAt && (specialist?.id ?? specialistId) === specialistId,
          ),
        ),
      })),
    );
  });
}

function dayPilotColors({ color, contrastColor }: ReturnType<typeof colorsOf>) {
  return { backColor: color, borderColor: 'var(--mat-sys-surface)', fontColor: contrastColor };
}
