import { Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, applyEach, form, required, validate } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Api } from '../../../core/api';
import { SpecialistHours } from '../../../core/booking-models';
import { longDay } from '../../../core/dates';
import { CancellingChange } from '../cancelling-change';
import { FormErrors } from '../form-errors';
import { refusal } from '../refusal';

export interface HoursDialogData {
  readonly path: string;
  readonly days: readonly string[];
  readonly specialist: SpecialistHours;
}

interface Day {
  date: string;
  // 'HH:mm', as a time field has them.
  ranges: { from: string; to: string }[];
}

@Component({
  selector: 'app-hours-dialog',
  imports: [
    FormErrors,
    FormField,
    FormRoot,
    MatButton,
    MatDialogModule,
    MatFormFieldModule,
    MatInput,
  ],
  template: `
    <form [formRoot]="form">
      <h2 mat-dialog-title>Hours of {{ specialist.name }}</h2>
      <mat-dialog-content class="flex flex-col gap-4">
        @for (day of form.days; track $index; let dayIndex = $index) {
          @let name = longDay(day.date().value());
          <fieldset class="border-b border-outline-variant pb-3">
            <legend class="font-medium">{{ name }}</legend>
            @for (range of day.ranges; track $index; let index = $index) {
              <div class="mt-2 flex flex-wrap items-start gap-3">
                <mat-form-field class="w-36" subscriptSizing="dynamic">
                  <mat-label>From</mat-label>
                  <input matInput type="time" [formField]="range.from" />
                  <mat-error>{{ range.from().errors()[0]?.message }}</mat-error>
                </mat-form-field>
                <mat-form-field class="w-36" subscriptSizing="dynamic">
                  <mat-label>To</mat-label>
                  <input matInput type="time" [formField]="range.to" />
                  <mat-error>{{ range.to().errors()[0]?.message }}</mat-error>
                </mat-form-field>
                <button
                  matButton
                  type="button"
                  [attr.aria-label]="'Remove these hours on ' + name"
                  (click)="remove(dayIndex, index)"
                >
                  Remove
                </button>
              </div>
            } @empty {
              <p class="text-sm text-on-surface-variant">Off</p>
            }
            <button
              matButton
              type="button"
              [attr.aria-label]="'Add hours on ' + name"
              (click)="add(dayIndex)"
            >
              Add hours
            </button>
            @if (dayIndex === 0) {
              <button matButton type="button" (click)="copyMonday()">
                Copy to Tuesday to Friday
              </button>
            }
          </fieldset>
        }
        <app-form-errors [form]="form" />
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Back</button>
        <button matButton="filled" type="submit" [disabled]="form().submitting()">Save</button>
      </mat-dialog-actions>
    </form>
  `,
})
export class HoursDialog {
  private readonly api = inject(Api);
  private readonly cancellingChange = inject(CancellingChange);
  private readonly data = inject<HoursDialogData>(MAT_DIALOG_DATA);
  private readonly dialog = inject<MatDialogRef<HoursDialog, boolean>>(MatDialogRef);

  protected readonly longDay = longDay;
  protected readonly specialist = this.data.specialist;
  private readonly model = signal<{ days: Day[] }>({
    days: this.data.days.map((date) => ({
      date,
      ranges: this.specialist.hours
        .filter((range) => range.date === date)
        .map(({ from, to }) => ({ from: from.slice(0, 5), to: to.slice(0, 5) })),
    })),
  });

  protected readonly form = form(
    this.model,
    (path) => {
      applyEach(path.days, (day) => {
        applyEach(day.ranges, (range) => {
          required(range.from, { message: 'Enter a time.' });
          required(range.to, { message: 'Enter a time.' });
          validate(range.to, ({ value, valueOf }) =>
            value() && value() <= valueOf(range.from)
              ? { kind: 'order', message: 'Must be later.' }
              : undefined,
          );
        });
      });
    },
    { submission: { action: () => refusal(() => this.save()) } },
  );

  protected add(day: number): void {
    this.change(day, (ranges) => {
      const last = ranges.at(-1);
      return [...ranges, last ? { from: last.to, to: '' } : { from: '09:00', to: '18:00' }];
    });
  }

  protected remove(day: number, index: number): void {
    this.change(day, (ranges) => ranges.filter((_, other) => other !== index));
  }

  protected copyMonday(): void {
    const monday = this.model().days[0].ranges;
    for (const day of [1, 2, 3, 4]) {
      this.change(day, () => monday.map((range) => ({ ...range })));
    }
  }

  private change(day: number, update: (ranges: Day['ranges']) => Day['ranges']): void {
    this.model.update(({ days }) => ({
      days: days.map((other, index) =>
        index === day ? { ...other, ranges: update(other.ranges) } : other,
      ),
    }));
  }

  private async save(): Promise<void> {
    const hours = this.model().days.flatMap(({ date, ranges }) =>
      ranges.map(({ from, to }) => ({ date, from: `${from}:00`, to: `${to}:00` })),
    );
    const isSaved = await this.cancellingChange.run((cancelBookings) =>
      this.api.put(this.data.path, { hours, cancelBookings }),
    );
    if (isSaved) {
      this.dialog.close(true);
    }
  }
}
