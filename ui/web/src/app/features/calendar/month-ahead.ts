import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { forkJoin, map } from 'rxjs';
import { Api } from '../../core/api';
import { bookedService } from '../../core/booked-service';
import { FreeDay, FreeTime, Organization, Service, Specialist } from '../../core/booking-models';
import { dateOf, timeOf } from '../../core/dates';
import { HomeOrganization } from '../../core/home-organization';
import { Notices } from '../../shared/components/notices';
import { BOOKED, CHOSEN, Colors, colorsOf, specialistColors } from './calendar-colors';
import { DayBlock, blocksOf } from './free-day';

const HALF_HOUR = 30 * 60 * 1000;

interface Choice {
  service?: string | null;
  // Their ids.
  specialists?: string | null;
  day?: string | null;
  startsAt?: string | null;
  // With whom and for what at that time, where several are possible.
  specialist?: string | null;
  timeService?: string | null;
}

const NO_TIME: Choice = { startsAt: null, specialist: null, timeService: null };

export interface CalendarBlock extends DayBlock {
  readonly id: string;
  readonly text: string;
  readonly toolTip: string;
  readonly colors: Colors;
  readonly specialistColor: string | undefined;
}

// The free times of this browser's Organization on every day that can be booked, and what is chosen in them. The customer
// chooses a Service, Specialists, both or neither, and the rest is included: everybody who performs the Service, or
// everything the Specialists perform. Every choice is kept in the address, so it survives signing in. Provided by each
// calendar page.
@Injectable()
export class MonthAhead {
  private readonly api = inject(Api);
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly notices = inject(Notices);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });
  private readonly path = `/organizations/${inject(HomeOrganization).id()}`;

  readonly organization = httpResource<Organization>(() => this.api.url(this.path));
  readonly services = httpResource<Service[]>(() => this.api.url(`${this.path}/services`));
  readonly specialists = httpResource<Specialist[]>(() => this.api.url(`${this.path}/specialists`));

  private readonly shows = computed(() =>
    this.organization.hasValue() ? this.organization.value() : undefined,
  );
  // With nothing chosen the page is about a Default Service, so it opens with times.
  private readonly standard = computed(() => {
    const service = bookedService(
      this.shows(),
      this.services.hasValue() ? this.services.value() : [],
      null,
    );
    return service ? [service] : [];
  });
  // What the customer can choose from: only that one where Services are not shown.
  private readonly offered = computed<readonly Service[]>(() =>
    this.shows()?.showsServices && this.services.hasValue()
      ? this.services.value()
      : this.standard(),
  );
  readonly chosenService = computed(() =>
    this.shows()?.showsServices
      ? this.offered().find(({ id }) => id === this.query().get('service'))
      : undefined,
  );

  // Whom the customer can choose from: nobody where Specialists are not shown.
  readonly performers = computed(() => {
    const chosen = this.chosenService();
    const services = chosen ? [chosen] : this.offered();
    return this.shows()?.showsSpecialists && this.specialists.hasValue()
      ? this.specialists
          .value()
          .map(({ id, name, serviceIds }, index) => ({
            id,
            name,
            serviceIds,
            colors: specialistColors(index),
          }))
          .filter(({ serviceIds }) => services.some(({ id }) => serviceIds.includes(id)))
      : [];
  });
  readonly chosenSpecialists = computed(() => {
    const ids = this.query().get('specialists')?.split(',') ?? [];
    return this.performers().filter(({ id }) => ids.includes(id));
  });
  readonly hasSelection = computed(
    () => !!this.chosenService() || this.chosenSpecialists().length > 0,
  );

  // The Services whose times are shown.
  readonly included = computed<readonly Service[]>(() => {
    const [chosen, specialists] = [this.chosenService(), this.chosenSpecialists()];
    if (chosen) {
      return [chosen];
    }
    return specialists.length
      ? this.offered().filter(({ id }) =>
          specialists.some(({ serviceIds }) => serviceIds.includes(id)),
        )
      : this.standard();
  });
  // The Specialists whose times are shown.
  readonly selected = computed(() => {
    const chosen = this.chosenSpecialists();
    return chosen.length
      ? chosen
      : this.performers().filter(({ serviceIds }) =>
          this.included().some(({ id }) => serviceIds.includes(id)),
        );
  });

  // One answer for each of those Services.
  readonly days = rxResource({
    // As text, so the same Services are not asked for again.
    params: () => idsOf(this.included()) ?? undefined,
    stream: ({ params }) =>
      forkJoin(
        params
          .split(',')
          .map((serviceId) =>
            this.http
              .get<FreeDay[]>(this.api.url(`${this.path}/free-days?serviceId=${serviceId}`))
              .pipe(map((days) => ({ serviceId, days }))),
          ),
      ),
  });

  // Without those who are not selected. A time that names nobody stays: nobody can be chosen there yet.
  readonly shownDays = computed<readonly FreeDay[]>(() => {
    const selected = new Set(this.selected().map(({ id }) => id));
    const answers = this.days.hasValue() ? this.days.value() : [];
    return (answers.at(0)?.days ?? []).map((day) => ({
      ...day,
      times: together(
        answers
          .flatMap(({ days }) => days.find(({ date }) => date === day.date)?.times ?? [])
          .map(({ startsAt, specialistIds }) => ({
            startsAt,
            specialistIds: specialistIds.filter((id) => selected.has(id)),
            isForAnyone: !specialistIds.length,
          }))
          .filter((time) => time.isForAnyone || time.specialistIds.length),
      ),
      booked: day.booked.filter(({ specialistId }) => selected.has(specialistId)),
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

  // What fits at the chosen time, as soon as it is known with whom. Of only one there is nothing to choose either.
  readonly possibleServices = computed(() => {
    const time = this.time();
    return time && (this.specialist() || !time.specialistIds.length)
      ? this.included().filter(({ id }) => this.isFree(id, time.startsAt))
      : [];
  });
  readonly service = computed(() => {
    const services = this.possibleServices();
    return services.length === 1
      ? services[0]
      : services.find(({ id }) => id === this.query().get('timeService'));
  });

  // Half an hour after the chosen time, if the same can be booked then.
  readonly later = computed(() => {
    const [time, service] = [this.time(), this.service()];
    if (!time || !service) {
      return undefined;
    }
    const start = Date.parse(time.startsAt) + HALF_HOUR;
    const later = this.day()?.times.find(({ startsAt }) => Date.parse(startsAt) === start);
    return later && this.isFree(service.id, later.startsAt) ? later.startsAt : undefined;
  });

  // What the calendar of the open day draws.
  readonly blocks = computed<CalendarBlock[]>(() => {
    const day = this.day();
    if (!day) {
      return [];
    }
    const [time, specialist] = [this.time()?.startsAt, this.specialist()];
    return blocksOf(day).map((block) => {
      const performer = this.performers().find(({ id }) => id === block.specialistId);
      const isBooked = !block.starts.length;
      const isChosen =
        !!time &&
        block.starts.includes(time) &&
        (!specialist || specialist.id === block.specialistId);
      const text = isBooked ? 'Booked' : timeOf(isChosen ? time : block.start);
      const freeColors = isChosen ? CHOSEN : (performer?.colors ?? colorsOf(day));
      return {
        ...block,
        id: `${block.start} ${block.specialistId}`,
        text,
        toolTip: performer ? `${text}, ${performer.name}` : text,
        colors: isBooked ? BOOKED : freeColors,
        specialistColor: performer?.colors.color,
      };
    });
  });

  readonly sending = signal(false);

  // Opening a day is a step to come back from; every other choice replaces the one before.
  open(day: string | null): void {
    this.go({ day, ...NO_TIME }, false);
  }

  // The chosen one again takes the choice back. Of the chosen Specialists those who perform it stay.
  chooseService(serviceId: string): void {
    const service = serviceId === this.chosenService()?.id ? null : serviceId;
    const staying = this.chosenSpecialists().filter(
      ({ serviceIds }) => !service || serviceIds.includes(service),
    );
    this.go({ service, specialists: idsOf(staying), ...NO_TIME });
  }

  // A chosen one again takes the choice back.
  chooseSpecialist(specialistId: string): void {
    const chosen = this.chosenSpecialists();
    const others = chosen.filter(({ id }) => id !== specialistId);
    const next = others.length < chosen.length ? others : [...chosen, { id: specialistId }];
    this.go({ specialists: idsOf(next), ...NO_TIME });
  }

  reset(): void {
    this.go({ service: null, specialists: null, ...NO_TIME });
  }

  chooseTime(
    startsAt: string,
    specialist: string | null = null,
    timeService: string | null = null,
  ): void {
    this.go({ startsAt, specialist, timeService });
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

  // For the Service itself, because a time can be there for a shorter one only.
  private isFree(serviceId: string, startsAt: string): boolean {
    const specialistId = this.specialist()?.id;
    const answers = this.days.hasValue() ? this.days.value() : [];
    const day = answers
      .find((answer) => answer.serviceId === serviceId)
      ?.days.find(({ date }) => date === dateOf(startsAt));
    return !!day?.times.some(
      (time) =>
        time.startsAt === startsAt && (!specialistId || time.specialistIds.includes(specialistId)),
    );
  }

  private go(choice: Choice, replaceUrl = true): void {
    void this.router.navigate([], {
      queryParams: choice,
      queryParamsHandling: 'merge',
      replaceUrl,
    });
  }
}

const idsOf = (items: readonly { readonly id: string }[]) =>
  items.length ? items.map(({ id }) => id).join() : null;

// The times of several Services as one list: who can be booked at each, for any of them.
function together(times: readonly FreeTime[]): FreeTime[] {
  const ids = new Map<string, Set<string>>();
  for (const { startsAt, specialistIds } of times) {
    ids.set(startsAt, new Set([...(ids.get(startsAt) ?? []), ...specialistIds]));
  }
  return [...ids]
    .map(([startsAt, specialistIds]) => ({ startsAt, specialistIds: [...specialistIds] }))
    .sort((a, b) => Date.parse(a.startsAt) - Date.parse(b.startsAt));
}
