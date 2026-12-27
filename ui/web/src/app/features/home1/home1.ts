import { Component, ViewEncapsulation, computed, inject } from '@angular/core';
import { CalendarOptions, FullCalendarModule } from '@fullcalendar/angular';
import dayGridPlugin from '@fullcalendar/angular/daygrid';
import interactionPlugin from '@fullcalendar/angular/interaction';
import themePlugin from '@fullcalendar/angular/themes/monarch';
import timeGridPlugin from '@fullcalendar/angular/timegrid';
import { addDays, addWeeks, daysOf, rangeLabel, weekOf } from '../../core/dates';
import { colorsOf } from '../calendar/calendar-colors';
import { CalendarPage } from '../calendar/calendar-page';
import { HOUR_HEIGHT, hoursOf, summaryOf } from '../calendar/free-day';
import { CalendarBlock, MonthAhead } from '../calendar/month-ahead';
import { MonthSwitch, shownMonth } from '../calendar/month-switch';

const WEEKS_SHOWN = 5;

const COMMON: CalendarOptions = {
  plugins: [themePlugin, dayGridPlugin, timeGridPlugin, interactionPlugin],
  headerToolbar: false,
  height: 'auto',
  firstDay: 1,
  locale: 'en-GB',
  timeZone: 'UTC',
};

@Component({
  selector: 'app-home1',
  imports: [CalendarPage, FullCalendarModule, MonthSwitch],
  providers: [MonthAhead],
  // The calendar's own elements are not this component's, so its styles have to be global.
  encapsulation: ViewEncapsulation.None,
  styleUrl: './home1.css',
  template: `
    <app-calendar-page>
      <ng-template>
        @if (dayOptions(); as options) {
          <full-calendar [options]="options" />
        } @else if (monthOptions(); as options) {
          <app-month-switch
            [label]="monthLabel()"
            [at]="at()"
            [count]="months().length"
            (move)="at.set($event)"
          />
          <full-calendar [options]="options" />
        }
      </ng-template>
    </app-calendar-page>
  `,
})
export default class Home1 {
  protected readonly month = inject(MonthAhead);

  // Whole weeks from this one, rather than calendar months: the first of those can be nearly over.
  protected readonly months = computed(() => {
    const days = this.month.shownDays();
    if (!days.length) {
      return [];
    }
    const next = daysOf(addWeeks(weekOf(days[0].date), WEEKS_SHOWN))[0];
    return [days.filter(({ date }) => date < next), days.filter(({ date }) => date >= next)];
  });
  protected readonly at = shownMonth(this.month, this.months);
  protected readonly monthLabel = computed(() => {
    const days = this.months()[this.at()];
    return rangeLabel(days[0].date, days[days.length - 1].date);
  });

  protected readonly monthOptions = computed<CalendarOptions | null>(() => {
    const days = this.months()[this.at()];
    if (this.month.day() || !days) {
      return null;
    }
    const [first, last] = [days[0].date, days[days.length - 1].date];
    const start = daysOf(weekOf(first))[0];
    const end = addDays(daysOf(weekOf(last))[6], 1);
    return {
      ...COMMON,
      initialView: 'monthAhead',
      monthStartFormat: { day: 'numeric', month: 'short' },
      initialDate: first,
      now: first,
      views: { monthAhead: { type: 'dayGrid', visibleRange: { start, end } } },
      validRange: { start: first, end: addDays(last, 1) },
      events: days
        .filter((day) => day.times.length)
        .map((day) => ({
          start: day.date,
          allDay: true,
          title: summaryOf(day),
          ...colorsOf(day),
        })),
      dateClick: ({ dateStr }) => this.month.open(dateStr),
      eventClick: ({ event }) => this.month.open(event.startStr),
    };
  });

  protected readonly dayOptions = computed<CalendarOptions | null>(() => {
    const [day, blocks] = [this.month.day(), this.month.blocks()];
    if (!day || !blocks.length) {
      return null;
    }
    const { from, to } = hoursOf(day);
    return {
      ...COMMON,
      initialView: 'timeGridDay',
      initialDate: day.date,
      allDaySlot: false,
      dayHeaders: false,
      slotDuration: { hours: 1 },
      slotMinHeight: HOUR_HEIGHT,
      slotMinTime: { hours: from },
      slotMaxTime: { hours: to },
      displayEventTime: false,
      slotEventOverlap: false,
      eventOrder: 'order',
      eventOrderStrict: true,
      events: blocks.map((block) => ({
        id: block.id,
        title: block.text,
        start: block.start,
        end: block.end,
        ...block.colors,
        order: this.month.selected().findIndex(({ id }) => id === block.specialistId),
        block,
      })),
      eventDidMount: ({ el, event }) => {
        const block = event.extendedProps['block'] as CalendarBlock;
        el.title = block.toolTip;
        if (!block.starts.length) {
          el.style.borderInlineStart = `6px solid ${block.specialistColor}`;
        }
      },
      eventClick: ({ event }) => {
        const { starts, specialistId } = event.extendedProps['block'] as CalendarBlock;
        if (starts.length) {
          this.month.chooseTime(starts[0], specialistId);
        }
      },
    };
  });
}
