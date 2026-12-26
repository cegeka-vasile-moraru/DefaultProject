import { httpResource } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { RouterLink } from '@angular/router';
import { Api } from '../../../core/api';
import { Organization } from '../../../core/booking-models';
import { LoadState } from '../../../shared/components/load-state';
import { OrganizationLogo } from '../../../shared/components/organization-logo';
import { NewOrganizationDialog } from './new-organization-dialog';

// Every active Organization, not only one's own: there are no roles yet (ADR-0012).
@Component({
  selector: 'app-manage-organizations',
  imports: [LoadState, MatButton, OrganizationLogo, RouterLink],
  template: `
    <div class="mx-auto flex max-w-3xl flex-col gap-6">
      <header class="flex flex-wrap items-center justify-between gap-4">
        <h1>Organizations</h1>
        <button matButton="filled" (click)="add()">New organization</button>
      </header>
      @if (organizations.hasValue()) {
        <ul class="divide-y divide-outline-variant">
          @for (organization of organizations.value(); track organization.id) {
            <li>
              <a
                [routerLink]="['/manage', organization.id]"
                class="flex items-center gap-4 rounded-lg p-3 hover:bg-surface-container"
              >
                <app-organization-logo [organization]="organization" />
                <span class="text-lg font-medium">{{ organization.name }}</span>
              </a>
            </li>
          } @empty {
            <li>There are no organizations yet. Add the first one.</li>
          }
        </ul>
        <p class="text-sm text-on-surface-variant">
          An inactive organization is not listed here. Open it with the address of its own page.
        </p>
      } @else {
        <app-load-state [resource]="organizations" />
      }
    </div>
  `,
})
export default class ManageOrganizations {
  private readonly api = inject(Api);
  private readonly dialog = inject(MatDialog);

  protected readonly organizations = httpResource<Organization[]>(() =>
    this.api.url('/organizations'),
  );

  protected add(): void {
    this.dialog.open(NewOrganizationDialog, { width: '28rem' });
  }
}
