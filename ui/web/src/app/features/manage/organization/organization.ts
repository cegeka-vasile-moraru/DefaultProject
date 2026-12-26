import { Component, inject } from '@angular/core';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { LoadState } from '../../../shared/components/load-state';
import { OrganizationLogo } from '../../../shared/components/organization-logo';
import { ManagedOrganization } from '../managed-organization';

@Component({
  selector: 'app-manage-organization',
  imports: [LoadState, MatTabsModule, OrganizationLogo, RouterLink, RouterLinkActive, RouterOutlet],
  providers: [ManagedOrganization],
  template: `
    <div class="mx-auto flex max-w-6xl flex-col gap-6">
      @if (organization.profile.hasValue()) {
        @let profile = organization.profile.value();
        <header class="flex items-center gap-4">
          <app-organization-logo [organization]="profile" />
          <div>
            <h1>{{ profile.name }}</h1>
            @if (profile.isActive) {
              <a class="text-primary underline" [routerLink]="organization.path()">Public page</a>
            } @else {
              <p>Inactive: customers cannot find or book it.</p>
            }
          </div>
        </header>
        <nav mat-tab-nav-bar [tabPanel]="panel" aria-label="Organization">
          @for (tab of tabs; track tab.path) {
            <a
              mat-tab-link
              [routerLink]="tab.path"
              routerLinkActive
              #link="routerLinkActive"
              [active]="link.isActive"
              >{{ tab.label }}</a
            >
          }
        </nav>
        <mat-tab-nav-panel #panel><router-outlet /></mat-tab-nav-panel>
      } @else {
        <app-load-state [resource]="organization.profile" />
      }
    </div>
  `,
})
export default class ManageOrganization {
  protected readonly organization = inject(ManagedOrganization);
  protected readonly tabs = [
    { path: 'week', label: 'Week' },
    { path: 'specialists', label: 'Specialists' },
    { path: 'services', label: 'Services' },
    { path: 'details', label: 'Details' },
  ];
}
