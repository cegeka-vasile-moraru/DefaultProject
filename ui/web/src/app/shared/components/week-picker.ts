import { Component, computed, input, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { addWeeks, weekLabel } from '../../core/dates';

@Component({
  selector: 'app-week-picker',
  imports: [MatButton],
  host: { class: 'flex flex-wrap items-center gap-3' },
  template: `
    <button matButton="outlined" [disabled]="atFirst()" (click)="move(-1)">Previous week</button>
    <button matButton="outlined" [disabled]="atLast()" (click)="move(1)">Next week</button>
    <span aria-live="polite" class="font-medium">{{ label() }}</span>
  `,
})
export class WeekPicker {
  readonly week = input.required<string>();
  readonly first = input<string>();
  readonly last = input<string>();
  readonly weekChange = output<string>();

  protected readonly label = computed(() => weekLabel(this.week()));
  // 'YYYY-Www' sorts as text.
  protected readonly atFirst = computed(() => this.week() <= (this.first() ?? ''));
  protected readonly atLast = computed(() => this.week() >= (this.last() ?? '9999'));

  protected move(weeks: number): void {
    this.weekChange.emit(addWeeks(this.week(), weeks));
  }
}
