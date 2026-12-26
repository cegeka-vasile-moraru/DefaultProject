import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { Router } from '@angular/router';
import { Api } from '../../core/api';
import {
  FreeTimes,
  Organization as OrganizationModel,
  Service,
  Specialist,
} from '../../core/booking-models';
import { addWeeks, dateOf, longDay, timeOf, today, weekFrom, weekOf } from '../../core/dates';
import { HomeOrganization } from '../../core/home-organization';
import { money } from '../../core/money';
import { SessionService } from '../../core/session';
import { LoadState } from '../../shared/components/load-state';
import { Notices } from '../../shared/components/notices';
import { OrganizationLogo } from '../../shared/components/organization-logo';
import { WeekPicker } from '../../shared/components/week-picker';
import { ChoiceButton } from './choice-button';
import { TimePicker } from './time-picker';

// The API takes a Booking at most this far ahead.
const WEEKS_AHEAD = 8;

interface Choice {
  serviceId?: string;
  specialistId?: string | null;
  week?: string;
  startsAt?: string | null;
}

// An Organization's public page, where a Customer books. Every choice is kept in the address, so it survives signing in
// and can be shared.
@Component({
  selector: 'app-organization',
  imports: [ChoiceButton, LoadState, MatButton, OrganizationLogo, TimePicker, WeekPicker],
  template: `
    <div class="mx-auto flex max-w-4xl flex-col gap-8">
      @if (organization.hasValue()) {
        @let profile = organization.value();
        <header class="flex items-start gap-4">
          <app-organization-logo [organization]="profile" />
          <div class="flex min-w-0 flex-col gap-1">
            <h1>{{ profile.name }}</h1>
            @if (profile.address) {
              <p>{{ profile.address }}</p>
            }
            <p class="flex flex-wrap gap-x-4 text-sm">
              @if (profile.phone) {
                <a class="text-primary underline" [href]="'tel:' + profile.phone">{{
                  profile.phone
                }}</a>
              }
              @if (profile.email) {
                <a class="text-primary underline" [href]="'mailto:' + profile.email">{{
                  profile.email
                }}</a>
              }
              @if (profile.website) {
                <a class="text-primary underline" [href]="profile.website" rel="noopener"
                  >Website</a
                >
              }
            </p>
          </div>
        </header>

        @if (!profile.isActive) {
          <p>This organization takes no bookings at the moment.</p>
        } @else {
          @if (!services.hasValue()) {
            <app-load-state [resource]="services" />
          } @else if (profile.showsServices || !service()) {
            <section class="flex flex-col gap-3">
              <h2 class="text-xl">Service</h2>
              <div class="grid gap-3 sm:grid-cols-2">
                @for (item of services.value(); track item.id) {
                  <app-choice-button
                    [label]="item.name"
                    [detail]="item.durationMinutes + ' min, ' + money(item)"
                    [chosen]="item.id === service()?.id"
                    (choose)="choose({ serviceId: item.id, specialistId: null, startsAt: null })"
                  />
                } @empty {
                  <p>There is nothing to book here yet.</p>
                }
              </div>
            </section>
          }

          @if (service()) {
            <section class="flex flex-col gap-4">
              <h2 class="text-xl">Time</h2>
              <app-week-picker
                [week]="shownWeek()"
                [first]="firstWeek"
                [last]="lastWeek"
                (weekChange)="choose({ week: $event, startsAt: null })"
              />

              @if (weekTimes.hasValue()) {
                @if (choosesSpecialist()) {
                  <h3 class="text-base font-medium">With whom?</h3>
                  @if (specialists.hasValue()) {
                    <div class="grid gap-3 sm:grid-cols-3">
                      @for (item of performers(); track item.id) {
                        <app-choice-button
                          [label]="item.name"
                          [chosen]="item.id === specialistId()"
                          (choose)="choose({ specialistId: item.id, startsAt: null })"
                        />
                      } @empty {
                        <p>Nobody offers this service at the moment.</p>
                      }
                    </div>
                  } @else {
                    <app-load-state [resource]="specialists" />
                  }
                } @else if (isRequest() && weekTimes.value().times.length) {
                  <p class="rounded-lg bg-surface-container p-4">
                    The hours of this week are not confirmed yet. You can send a request now, and
                    {{ profile.name }} confirms it with one of its specialists.
                  </p>
                }

                @if (times(); as times) {
                  @if (times.hasValue()) {
                    <app-time-picker
                      [times]="times.value().times"
                      [chosen]="startsAt()"
                      (choose)="choose({ startsAt: $event })"
                    />
                  } @else {
                    <app-load-state [resource]="times" />
                  }
                }
              } @else {
                <app-load-state [resource]="weekTimes" />
              }
            </section>
          }

          @if (isTaken()) {
            <p role="alert">The time you chose is not free any more. Choose another one.</p>
          }
          @if (summary(); as summary) {
            <section
              class="sticky bottom-0 flex flex-wrap items-center justify-between gap-4 rounded-xl bg-primary-container p-4 text-on-primary-container"
            >
              <div>
                <h2 class="text-lg font-medium">{{ summary.what }}</h2>
                <p>{{ summary.when }}</p>
                <p>{{ summary.price }}</p>
              </div>
              @if (session.signedIn()) {
                <button matButton="filled" [disabled]="sending()" (click)="book()">
                  {{ isRequest() ? 'Send request' : 'Book' }}
                </button>
              } @else {
                <a matButton="filled" [href]="session.signInUrl()">
                  Sign in to {{ isRequest() ? 'send the request' : 'book' }}
                </a>
              }
            </section>
          }
        }
      } @else {
        <app-load-state [resource]="organization" />
      }
    </div>
  `,
})
export default class Organization {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly notices = inject(Notices);
  protected readonly session = inject(SessionService);

  // From the address.
  readonly organizationId = input.required<string>();
  readonly serviceId = input<string>();
  readonly specialistId = input<string>();
  readonly week = input<string>();
  readonly startsAt = input<string>();

  protected readonly money = money;
  protected readonly firstWeek = weekOf(today());
  protected readonly lastWeek = addWeeks(this.firstWeek, WEEKS_AHEAD);
  protected readonly shownWeek = computed(() => weekFrom(this.week()));

  private readonly path = computed(() => `/organizations/${this.organizationId()}`);
  protected readonly organization = httpResource<OrganizationModel>(() =>
    this.api.url(this.path()),
  );
  protected readonly services = httpResource<Service[]>(() =>
    this.api.url(`${this.path()}/services`),
  );
  protected readonly specialists = httpResource<Specialist[]>(() =>
    this.api.url(`${this.path()}/specialists`),
  );

  private readonly shows = computed(() =>
    this.organization.hasValue() ? this.organization.value() : undefined,
  );

  // Until one is chosen, a Default Service, so the page opens on a week with its times: it can be booked in every week.
  protected readonly service = computed(() => {
    const services = this.services.hasValue() ? this.services.value() : [];
    const chosen = this.shows()?.showsServices === false ? undefined : this.serviceId();
    return chosen
      ? services.find((service) => service.id === chosen)
      : (services.find((service) => service.isDefault) ?? services.at(0));
  });
  protected readonly performers = computed(() =>
    this.specialists.hasValue()
      ? this.specialists
          .value()
          .filter((specialist) => specialist.serviceIds.includes(this.service()?.id ?? ''))
      : [],
  );
  private readonly specialist = computed(() =>
    this.performers().find((specialist) => specialist.id === this.specialistId()),
  );

  // Asked for everybody first: only the answer tells whether the week is confirmed, and before that the API refuses to
  // answer for one Specialist.
  protected readonly weekTimes = httpResource<FreeTimes>(() => {
    const service = this.service();
    return service && this.freeTimesUrl({ serviceId: service.id });
  });
  private readonly specialistTimes = httpResource<FreeTimes>(() => {
    const [service, specialist] = [this.service(), this.specialist()];
    return service && specialist && this.choosesSpecialist()
      ? this.freeTimesUrl({ serviceId: service.id, specialistId: specialist.id })
      : undefined;
  });
  private readonly isConfirmed = computed(
    () => this.weekTimes.hasValue() && this.weekTimes.value().isConfirmed,
  );
  protected readonly isRequest = computed(() => !this.isConfirmed());
  protected readonly choosesSpecialist = computed(
    () => this.isConfirmed() && !!this.shows()?.showsSpecialists,
  );
  // None until the Specialist is chosen, where there is one to choose.
  protected readonly times = computed(() => {
    if (!this.choosesSpecialist()) {
      return this.weekTimes;
    }
    return this.specialist() ? this.specialistTimes : null;
  });

  private readonly isFree = computed(() => {
    const times = this.times();
    return times?.hasValue() ? times.value().times.includes(this.startsAt() ?? '') : null;
  });
  protected readonly isTaken = computed(() => !!this.startsAt() && this.isFree() === false);
  protected readonly summary = computed(() => {
    const [service, startsAt] = [this.service(), this.startsAt()];
    if (!service || !startsAt || !this.isFree()) {
      return null;
    }
    const specialist = this.choosesSpecialist() ? this.specialist() : undefined;
    return {
      what: specialist ? `${service.name} with ${specialist.name}` : service.name,
      when: `${longDay(dateOf(startsAt))}, ${timeOf(startsAt)}`,
      price: `${service.durationMinutes} min, ${money(service)}`,
    };
  });

  protected readonly sending = signal(false);

  constructor() {
    const home = inject(HomeOrganization);
    effect(() => {
      if (this.organization.hasValue() && this.organization.value().isActive) {
        home.remember(this.organizationId());
      } else if (this.organization.hasValue() || this.organization.statusCode() === 404) {
        home.forget(this.organizationId());
      }
    });
  }

  protected choose(choice: Choice): void {
    void this.router.navigate([], {
      queryParams: { serviceId: this.service()?.id, ...choice },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  protected async book(): Promise<void> {
    const isRequest = this.isRequest();
    this.sending.set(true);
    try {
      await this.api.post(`${this.path()}/bookings`, {
        bookingId: crypto.randomUUID(),
        serviceId: this.service()?.id,
        specialistId: this.choosesSpecialist() ? this.specialistId() : null,
        startsAt: this.startsAt(),
      });
      this.notices.done(isRequest ? 'Your request is sent.' : 'Your booking is confirmed.');
      await this.router.navigateByUrl('/bookings');
    } catch (error) {
      this.notices.failed(error);
      // Someone else was faster, or the week was confirmed meanwhile: show what is possible now.
      this.weekTimes.reload();
      this.specialistTimes.reload();
    } finally {
      this.sending.set(false);
    }
  }

  private freeTimesUrl(query: Record<string, string>): string {
    const parameters = new URLSearchParams(query).toString();
    return this.api.url(`${this.path()}/weeks/${this.shownWeek()}/free-times?${parameters}`);
  }
}
