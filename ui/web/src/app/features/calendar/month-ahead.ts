import { httpResource } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { Api } from '../../core/api';
import { bookedService } from '../../core/booked-service';
import { FreeDay, Organization, Service, Specialist } from '../../core/booking-models';
import { HomeOrganization } from '../../core/home-organization';
import { Notices } from '../../shared/components/notices';

interface Choice {
  service?: string;
  // The ids of those still selected, or null for all of them.
  specialists?: string | null;
  day?: string | null;
  startsAt?: string | null;
  specialist?: string | null;
}

// The free times of this browser's Organization on every day that can be booked, and what is chosen in them. Every choice
// is kept in the address, so it survives signing in. Provided by each calendar page.
@Injectable()
export class MonthAhead {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly notices = inject(Notices);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });
  private readonly path = `/organizations/${inject(HomeOrganization).id()}`;

  readonly organization = httpResource<Organization>(() => this.api.url(this.path));
  readonly services = httpResource<Service[]>(() => this.api.url(`${this.path}/services`));
  readonly specialists = httpResource<Specialist[]>(() => this.api.url(`${this.path}/specialists`));

  readonly service = computed(() =>
    this.organization.hasValue() && this.services.hasValue()
      ? bookedService(this.organization.value(), this.services.value(), this.query().get('service'))
      : undefined,
  );
  readonly days = httpResource<FreeDay[]>(() => {
    const service = this.service();
    return service && this.api.url(`${this.path}/free-days?serviceId=${service.id}`);
  });

  // Whom the customer can choose from: nobody where Specialists are not shown.
  readonly performers = computed(() => {
    const service = this.service();
    return service && this.organization.value()?.showsSpecialists && this.specialists.hasValue()
      ? this.specialists
          .value()
          .filter((specialist) => specialist.serviceIds.includes(service.id))
          .map(({ id, name }) => ({ id, name }))
      : [];
  });
  readonly selected = computed(() => {
    const ids = this.query().get('specialists')?.split(',');
    return this.performers().filter(({ id }) => !ids || ids.includes(id));
  });

  // Without the times of those who are not selected. A time that names nobody stays: nobody can be chosen there yet.
  readonly shownDays = computed<readonly FreeDay[]>(() => {
    const selected = new Set(this.selected().map(({ id }) => id));
    return (this.days.hasValue() ? this.days.value() : []).map((day) => ({
      ...day,
      times: day.times
        .map((time) => ({
          startsAt: time.startsAt,
          specialistIds: time.specialistIds.filter((id) => selected.has(id)),
          isForAnyone: !time.specialistIds.length,
        }))
        .filter((time) => time.isForAnyone || time.specialistIds.length),
    }));
  });
  readonly day = computed(() =>
    this.shownDays().find((day) => day.date === this.query().get('day')),
  );
  readonly time = computed(() =>
    this.day()?.times.find((time) => time.startsAt === this.query().get('startsAt')),
  );
  readonly isTaken = computed(
    () => this.query().has('startsAt') && this.days.hasValue() && !this.time(),
  );

  // Who is free at the chosen time. Of only one there is nothing to choose.
  readonly candidates = computed(() =>
    this.selected().filter(({ id }) => this.time()?.specialistIds.includes(id)),
  );
  readonly specialist = computed(() => {
    const candidates = this.candidates();
    return candidates.length === 1
      ? candidates[0]
      : candidates.find(({ id }) => id === this.query().get('specialist'));
  });

  readonly sending = signal(false);

  namesOf(specialistIds: readonly string[]): string {
    return this.performers()
      .filter(({ id }) => specialistIds.includes(id))
      .map(({ name }) => name)
      .join(', ');
  }

  // Opening a day is a step to come back from; every other choice replaces the one before.
  open(day: string | null): void {
    this.go({ day, startsAt: null, specialist: null }, false);
  }

  chooseService(service: string): void {
    this.go({ service, specialists: null, startsAt: null, specialist: null });
  }

  toggle(specialistId: string): void {
    const ids = this.selected().map(({ id }) => id);
    const next = ids.includes(specialistId)
      ? ids.filter((id) => id !== specialistId)
      : [...ids, specialistId];
    this.go({
      specialists: next.length === this.performers().length ? null : next.join(),
      startsAt: null,
      specialist: null,
    });
  }

  chooseTime(startsAt: string, specialist: string | null = null): void {
    this.go({ startsAt, specialist });
  }

  async book(): Promise<void> {
    const isRequest = !this.day()?.isConfirmed;
    this.sending.set(true);
    try {
      await this.api.post(`${this.path}/bookings`, {
        bookingId: crypto.randomUUID(),
        serviceId: this.service()?.id,
        specialistId: this.specialist()?.id ?? null,
        startsAt: this.time()?.startsAt,
      });
      this.notices.done(isRequest ? 'Your request is sent.' : 'Your booking is confirmed.');
      await this.router.navigateByUrl('/bookings');
    } catch (error) {
      this.notices.failed(error);
      // Someone else was faster, or the week was confirmed meanwhile: show what is possible now.
      this.days.reload();
    } finally {
      this.sending.set(false);
    }
  }

  private go(choice: Choice, replaceUrl = true): void {
    void this.router.navigate([], {
      queryParams: { service: this.service()?.id, ...choice },
      queryParamsHandling: 'merge',
      replaceUrl,
    });
  }
}
