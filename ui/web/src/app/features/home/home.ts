import { httpResource } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../../core/api';
import { Organization } from '../../core/booking-models';
import { LoadState } from '../../shared/components/load-state';
import { OrganizationLogo } from '../../shared/components/organization-logo';

@Component({
  selector: 'app-home',
  imports: [LoadState, OrganizationLogo, RouterLink],
  template: `
    <div class="mx-auto flex max-w-5xl flex-col gap-6">
      <h1>Where do you want to book?</h1>
      @if (organizations.hasValue()) {
        <ul class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (organization of organizations.value(); track organization.id) {
            <li>
              <a
                [routerLink]="['/organizations', organization.id]"
                class="flex h-full items-center gap-4 rounded-xl border border-outline-variant p-4 hover:bg-surface-container"
              >
                <app-organization-logo [organization]="organization" />
                <span class="flex min-w-0 flex-col">
                  <span class="text-lg font-medium">{{ organization.name }}</span>
                  <span class="text-sm text-on-surface-variant">{{ organization.address }}</span>
                </span>
              </a>
            </li>
          } @empty {
            <li>There are no organizations yet.</li>
          }
        </ul>
      } @else {
        <app-load-state [resource]="organizations" />
      }
    </div>
  `,
})
export default class Home {
  private readonly api = inject(Api);

  protected readonly organizations = httpResource<Organization[]>(() =>
    this.api.url('/organizations'),
  );
}
