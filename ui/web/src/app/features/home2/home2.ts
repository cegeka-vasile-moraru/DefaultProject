import { Component, ViewEncapsulation, computed, inject } from '@angular/core';
import { DayPilot, DayPilotModule } from '@daypilot/daypilot-lite-angular';
import { Colors, colorsOf } from '../calendar/calendar-colors';
import { CalendarPage } from '../calendar/calendar-page';
import { HOUR_HEIGHT, hoursOf, summaryOf } from '../calendar/free-day';
import { CalendarBlock, MonthAhead } from '../calendar/month-ahead';
import { MonthSwitch, shownMonth } from '../calendar/month-switch';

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
  imports: [CalendarPage, DayPilotModule, MonthSwitch],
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
          <app-month-switch
            [label]="monthLabel()"
            [at]="at()"
            [count]="months().length"
            (move)="at.set($event)"
          />
          <daypilot-month [config]="config" [events]="days()" />
        }
      </ng-template>
    </app-calendar-page>
  `,
})
export default class Home2 {
  protected readonly month = inject(MonthAhead);

  // The free edition draws whole calendar months only.
  protected readonly months = computed(() => {
    const days = this.month.shownDays();
    const names = new Set(days.map(({ date }) => date.slice(0, 7)));
    return [...names].map((name) => days.filter(({ date }) => date.startsWith(name)));
  });
  protected readonly at = shownMonth(this.month, this.months);
  protected readonly monthLabel = computed(() =>
    MONTH.format(new Date(`${this.months()[this.at()][0].date}T00:00:00Z`)),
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
      startDate: this.months()[this.at()][0].date,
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
    const [day, blocks] = [this.month.day(), this.month.blocks()];
    if (!day || !blocks.length) {
      return null;
    }
    const { from, to } = hoursOf(day);
    const columns = this.month
      .selected()
      .filter(({ id }) => blocks.some(({ specialistId }) => specialistId === id));
    return {
      ...READ_ONLY,
      viewType: 'Resources',
      columns: columns.length
        ? columns.map(({ id, name }) => ({ id, name: '', toolTip: name }))
        : [{ id: ANYONE, name: '' }],
      headerHeight: 12,
      onBeforeHeaderRender: ({ header }) => {
        const column = columns.find(({ id }) => id === header.id);
        header.backColor = column?.colors.color ?? header.backColor;
      },
      startDate: day.date,
      timeFormat: 'Clock24Hours',
      cellDuration: 60,
      cellHeight: HOUR_HEIGHT,
      useEventBoxes: 'Never',
      businessBeginsHour: from,
      businessEndsHour: to,
      heightSpec: 'BusinessHoursNoScroll',
      durationBarVisible: false,
      timeRangeSelectedHandling: 'Disabled',
      onEventClick: ({ e }) => {
        const { starts, specialistId } = e.data.tags as CalendarBlock;
        if (starts.length) {
          this.month.chooseTime(starts[0], specialistId);
        }
      },
    };
  });
  protected readonly times = computed<DayPilot.EventData[]>(() =>
    this.month.blocks().map((block) => ({
      id: block.id,
      text: block.text,
      toolTip: block.toolTip,
      start: block.start,
      end: block.end,
      resource: block.specialistId ?? ANYONE,
      tags: block,
      ...dayPilotColors(block.colors),
    })),
  );
}

function dayPilotColors({ color, contrastColor }: Colors) {
  return { backColor: color, borderColor: 'var(--mat-sys-surface)', fontColor: contrastColor };
}
