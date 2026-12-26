import { httpResource } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { Api } from '../../core/api';
import { Organization } from '../../core/booking-models';

// The Organization in the address, shared by its page and the tabs in it.
@Injectable()
export class ManagedOrganization {
  private readonly api = inject(Api);
  private readonly params = toSignal(inject(ActivatedRoute).paramMap, { requireSync: true });

  readonly path = computed(() => `/organizations/${this.params().get('organizationId')}`);
  readonly managePath = computed(() => `${this.path()}/manage`);
  readonly profile = httpResource<Organization>(() => this.api.url(this.path()));
}
