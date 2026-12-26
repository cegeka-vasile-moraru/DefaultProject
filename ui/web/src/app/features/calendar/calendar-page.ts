import { NgTemplateOutlet } from '@angular/common';
import { Component, TemplateRef, computed, contentChild, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { longDay } from '../../core/dates';
import { money } from '../../core/money';
import { BookingBar } from '../../shared/components/booking-bar';
import { ChoiceButton } from '../../shared/components/choice-button';
import { LoadState } from '../../shared/components/load-state';
import { OrganizationLogo } from '../../shared/components/organization-logo';
import { MonthAhead } from './month-ahead';

// Everything around a calendar, whichever library draws the one inside: what it shows, the day that is open, and booking.
// The calendar comes in an <ng-template>, because DayPilot must be created in the document and not projected into it later.
@Component({
  selector: 'app-calendar-page',
  imports: [BookingBar, ChoiceButton, LoadState, MatButton, NgTemplateOutlet, OrganizationLogo],
  template: `
    <div class="mx-auto flex max-w-6xl flex-col gap-6">
      @if (month.organization.hasValue()) {
        @let organization = month.organization.value();
        <header class="flex items-center gap-4">
          <app-organization-logo [organization]="organization" />
          <div class="min-w-0">
            <h1>{{ organization.name }}</h1>
            @if (organization.address) {
              <p>{{ organization.address }}</p>
            }
          </div>
        </header>

        @if (!organization.isActive) {
          <p>This organization takes no bookings at the moment.</p>
        } @else if (!month.services.hasValue()) {
          <app-load-state [resource]="month.services" />
        } @else if (!month.services.value().length) {
          <p>There is nothing to book here yet.</p>
        } @else {
          @if (organization.showsServices) {
            <section class="flex flex-col gap-2">
              <h2 class="text-base font-medium">Service</h2>
              <div class="flex flex-wrap gap-2">
                @for (service of month.services.value(); track service.id) {
                  <app-choice-button
                    [label]="service.name"
                    [detail]="service.durationMinutes + ' min, ' + money(service)"
                    [chosen]="service.id === month.service()?.id"
                    (choose)="month.chooseService(service.id)"
                  />
                }
              </div>
            </section>
          }
          @if (month.performers().length) {
            <section class="flex flex-col gap-2">
              <h2 class="text-base font-medium">Specialists</h2>
              <div class="flex flex-wrap gap-2">
                @for (specialist of month.performers(); track specialist.id) {
                  <app-choice-button
                    [label]="specialist.name"
                    [chosen]="month.selected().includes(specialist)"
                    (choose)="month.toggle(specialist.id)"
                  />
                }
              </div>
            </section>
          }

          @if (month.days.hasValue()) {
            @if (month.day(); as day) {
              <div class="flex flex-wrap items-center gap-3">
                <button matButton="outlined" (click)="month.open(null)">Back to the month</button>
                <button
                  matButton
                  [disabled]="!previousDay()"
                  (click)="month.open(previousDay() ?? null)"
                >
                  Previous day
                </button>
                <button matButton [disabled]="!nextDay()" (click)="month.open(nextDay() ?? null)">
                  Next day
                </button>
                <h2 class="text-xl" aria-live="polite">{{ longDay(day.date) }}</h2>
              </div>
              @if (!day.times.length) {
                <p>There are no free times on this day.</p>
              } @else if (!day.isConfirmed) {
                <p class="rounded-lg bg-surface-container p-4">
                  The hours of this week are not confirmed yet. You can send a request now, and
                  {{ organization.name }} confirms it with one of its specialists.
                </p>
              }
            }
            <ng-container [ngTemplateOutlet]="calendar()" />
          } @else {
            <app-load-state [resource]="month.days" />
          }

          @if (month.isTaken()) {
            <p role="alert">The time you chose is not free any more. Choose another one.</p>
          }
          <div class="sticky bottom-0 z-10 flex flex-col gap-2">
            @if (month.candidates().length > 1 && !month.specialist()) {
              <section class="flex flex-col gap-2 rounded-xl bg-surface-container p-4">
                <h2 class="text-base font-medium">With whom?</h2>
                <div class="flex flex-wrap gap-2">
                  @for (specialist of month.candidates(); track specialist.id) {
                    <app-choice-button
                      [label]="specialist.name"
                      [chosen]="specialist === month.specialist()"
                      (choose)="month.chooseTime(month.time()!.startsAt, specialist.id)"
                    />
                  }
                </div>
              </section>
            }
            @if (month.time(); as time) {
              @if (month.specialist() || !month.candidates().length) {
                <app-booking-bar
                  [service]="month.service()!"
                  [specialistName]="month.specialist()?.name"
                  [startsAt]="time.startsAt"
                  [isRequest]="!month.day()!.isConfirmed"
                  [sending]="month.sending()"
                  (book)="month.book()"
                />
              }
            }
          </div>
        }
      } @else {
        <app-load-state [resource]="month.organization" />
      }
    </div>
  `,
})
export class CalendarPage {
  protected readonly calendar = contentChild.required(TemplateRef);
  protected readonly month = inject(MonthAhead);
  protected readonly money = money;
  protected readonly longDay = longDay;

  protected readonly previousDay = computed(() => this.dayBeside(-1));
  protected readonly nextDay = computed(() => this.dayBeside(1));

  private dayBeside(step: 1 | -1): string | undefined {
    const dates = this.month.shownDays().map((day) => day.date);
    const at = dates.indexOf(this.month.day()?.date ?? '');
    return at < 0 ? undefined : dates.at(at + step < 0 ? dates.length : at + step);
  }
}
