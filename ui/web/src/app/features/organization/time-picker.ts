import { Component, computed, input, linkedSignal, output } from '@angular/core';
import { MatButtonToggle, MatButtonToggleGroup } from '@angular/material/button-toggle';
import { dateOf, shortDay, timeOf } from '../../core/dates';

// One day at a time: a week can have over two hundred free times.
@Component({
  selector: 'app-time-picker',
  imports: [MatButtonToggle, MatButtonToggleGroup],
  host: { class: 'flex flex-col gap-4' },
  template: `
    @if (days().length) {
      <div class="overflow-x-auto">
        <mat-button-toggle-group
          aria-label="Day"
          hideSingleSelectionIndicator
          [value]="day()"
          (change)="day.set($event.value)"
        >
          @for (item of days(); track item) {
            <mat-button-toggle [value]="item">{{ shortDay(item) }}</mat-button-toggle>
          }
        </mat-button-toggle-group>
      </div>
      <div class="flex flex-wrap gap-2">
        @for (time of dayTimes(); track $index) {
          <button
            type="button"
            class="min-w-18 cursor-pointer rounded-lg border px-3 py-2 {{
              time === chosen()
                ? 'border-primary bg-primary text-on-primary'
                : 'border-outline-variant hover:bg-surface-container'
            }}"
            [attr.aria-pressed]="time === chosen()"
            (click)="choose.emit(time)"
          >
            {{ timeOf(time) }}
          </button>
        }
      </div>
    } @else {
      <p>There are no free times this week.</p>
    }
  `,
})
export class TimePicker {
  readonly times = input.required<readonly string[]>();
  readonly chosen = input<string>();
  readonly choose = output<string>();

  protected readonly shortDay = shortDay;
  protected readonly timeOf = timeOf;

  protected readonly days = computed(() => [...new Set(this.times().map(dateOf))]);
  // Stays on the same day when another Specialist's times come in, if they work that day.
  protected readonly day = linkedSignal<readonly string[], string | undefined>({
    source: this.days,
    computation: (days, previous) => {
      const wanted = previous?.value ?? dateOf(this.chosen() ?? '');
      return days.includes(wanted) ? wanted : days[0];
    },
  });
  protected readonly dayTimes = computed(() =>
    this.times().filter((time) => dateOf(time) === this.day()),
  );
}
