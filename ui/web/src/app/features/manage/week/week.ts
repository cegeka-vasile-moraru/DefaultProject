import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Api } from '../../../core/api';
import { SpecialistHours, WorkWeek } from '../../../core/booking-models';
import { daysOf, shortDay, today, weekFrom, weekOf } from '../../../core/dates';
import { Confirmation } from '../../../shared/components/confirm-dialog';
import { LoadState } from '../../../shared/components/load-state';
import { Notices } from '../../../shared/components/notices';
import { WeekPicker } from '../../../shared/components/week-picker';
import { ManagedOrganization } from '../managed-organization';
import { HoursDialog, HoursDialogData } from './hours-dialog';
import { WeekBookings } from './week-bookings';

// The hours of every Specialist in one week, confirming them, and the Bookings in it.
@Component({
  selector: 'app-manage-week',
  imports: [LoadState, MatButton, WeekBookings, WeekPicker],
  template: `
    <div class="flex flex-col gap-6 py-4">
      <app-week-picker [week]="shownWeek()" (weekChange)="show($event)" />
      @if (workWeek.hasValue()) {
        @let current = workWeek.value();
        <div
          class="flex flex-wrap items-center justify-between gap-4 rounded-xl p-4 {{
            current.isConfirmed
              ? 'bg-primary-container text-on-primary-container'
              : 'bg-surface-container'
          }}"
        >
          @if (current.isConfirmed) {
            <p>These hours are confirmed. Customers book a specialist directly.</p>
          } @else if (isOver()) {
            <p>This week is over. Its hours were never confirmed.</p>
          } @else {
            <p class="max-w-2xl">
              These hours are not confirmed yet. Those you have not entered are copied from the last
              confirmed week. Until you confirm, customers can only send requests.
            </p>
            <button
              matButton="filled"
              [disabled]="confirming() || !current.specialists.length"
              (click)="confirm()"
            >
              Confirm the week
            </button>
          }
        </div>

        <!-- Focusable, so a keyboard can scroll it on a narrow screen. -->
        <div class="overflow-x-auto" tabindex="0" role="region" aria-label="Hours">
          <table class="w-full border-collapse text-left text-sm">
            <thead>
              <tr class="border-b border-outline-variant">
                <th scope="col" class="p-2">Specialist</th>
                @for (day of days(); track day) {
                  <th scope="col" class="p-2 whitespace-nowrap">{{ shortDay(day) }}</th>
                }
                <td></td>
              </tr>
            </thead>
            <tbody>
              @for (row of rows(); track row.specialist.specialistId) {
                <tr class="border-b border-outline-variant">
                  <th scope="row" class="p-2 text-base font-medium">{{ row.specialist.name }}</th>
                  @for (ranges of row.days; track $index) {
                    <td class="p-2 whitespace-nowrap">
                      @for (range of ranges; track $index) {
                        <div>{{ range }}</div>
                      } @empty {
                        <span class="text-on-surface-variant">Off</span>
                      }
                    </td>
                  }
                  <td class="p-2 text-right">
                    @if (!isOver()) {
                      <button
                        matButton="outlined"
                        [attr.aria-label]="'Edit the hours of ' + row.specialist.name"
                        (click)="edit(row.specialist)"
                      >
                        Edit
                      </button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="9" class="p-2">
                    There are no active specialists. Add them under Specialists.
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <app-week-bookings [week]="current" (changed)="workWeek.reload()" />
      } @else {
        <app-load-state [resource]="workWeek" />
      }
    </div>
  `,
})
export default class ManageWeek {
  private readonly api = inject(Api);
  private readonly confirmation = inject(Confirmation);
  private readonly dialog = inject(MatDialog);
  private readonly notices = inject(Notices);
  private readonly organization = inject(ManagedOrganization);
  private readonly router = inject(Router);

  // From the address.
  readonly week = input<string>();

  protected readonly shortDay = shortDay;
  protected readonly shownWeek = computed(() => weekFrom(this.week()));
  protected readonly days = computed(() => daysOf(this.shownWeek()));
  // 'YYYY-Www' sorts as text.
  protected readonly isOver = computed(() => this.shownWeek() < weekOf(today()));
  private readonly path = computed(
    () => `${this.organization.managePath()}/weeks/${this.shownWeek()}`,
  );
  protected readonly workWeek = httpResource<WorkWeek>(() => this.api.url(this.path()));
  protected readonly confirming = signal(false);

  protected readonly rows = computed(() => {
    const specialists = this.workWeek.hasValue() ? this.workWeek.value().specialists : [];
    return specialists.map((specialist) => ({
      specialist,
      days: this.days().map((day) =>
        specialist.hours
          .filter(({ date }) => date === day)
          .map(({ from, to }) => `${from.slice(0, 5)}–${to.slice(0, 5)}`),
      ),
    }));
  });

  protected show(week: string): void {
    void this.router.navigate([], { queryParams: { week } });
  }

  protected async edit(specialist: SpecialistHours): Promise<void> {
    const dialog = this.dialog.open<HoursDialog, HoursDialogData, boolean>(HoursDialog, {
      data: {
        path: `${this.path()}/specialists/${specialist.specialistId}`,
        days: this.days(),
        specialist,
      },
      width: '40rem',
      maxWidth: '95vw',
    });
    if (await firstValueFrom(dialog.afterClosed())) {
      this.workWeek.reload();
    }
  }

  protected async confirm(): Promise<void> {
    const withoutHours = this.rows()
      .filter(({ specialist }) => !specialist.hours.length)
      .map(({ specialist }) => specialist.name);
    const isSure = await this.confirmation.ask({
      title: 'Confirm the hours of this week?',
      text: withoutHours.length
        ? 'The requests that fit are confirmed too. These specialists have no hours, so nobody can book them:'
        : 'The requests that fit are confirmed too. You can still change the hours afterwards.',
      lines: withoutHours,
      yes: 'Confirm',
    });
    if (!isSure) {
      return;
    }
    this.confirming.set(true);
    try {
      await this.api.post(`${this.path()}/confirm`);
      this.notices.done('The week is confirmed.');
    } catch (error) {
      this.notices.failed(error);
    } finally {
      this.confirming.set(false);
      this.workWeek.reload();
    }
  }
}
