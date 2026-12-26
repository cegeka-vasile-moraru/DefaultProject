import { httpResource } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { Api } from '../../../core/api';
import { Service, Specialist } from '../../../core/booking-models';
import { Confirmation } from '../../../shared/components/confirm-dialog';
import { LoadState } from '../../../shared/components/load-state';
import { Notices } from '../../../shared/components/notices';
import { CancellingChange } from '../cancelling-change';
import { ManagedOrganization } from '../managed-organization';
import { SpecialistDialog, SpecialistDialogData } from './specialist-dialog';

@Component({
  selector: 'app-manage-specialists',
  imports: [LoadState, MatButton],
  template: `
    <div class="flex flex-col gap-4 py-4">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <p>Customers can book a specialist in the weeks whose hours are confirmed.</p>
        <button matButton="filled" [disabled]="!services.hasValue()" (click)="edit()">
          Add specialist
        </button>
      </div>
      @if (!specialists.hasValue()) {
        <app-load-state [resource]="specialists" />
      } @else if (!services.hasValue()) {
        <app-load-state [resource]="services" />
      } @else {
        <ul class="divide-y divide-outline-variant">
          @for (specialist of specialists.value(); track specialist.id) {
            <li class="flex flex-wrap items-center justify-between gap-4 py-4">
              <div>
                <h2 class="text-base font-medium">
                  {{ specialist.name }}{{ specialist.isActive ? '' : ' (inactive)' }}
                </h2>
                <p class="text-sm text-on-surface-variant">
                  {{ servicesOf(specialist, services.value()) }}
                </p>
              </div>
              <div class="flex gap-2">
                <button
                  matButton="outlined"
                  [attr.aria-label]="'Edit ' + specialist.name"
                  (click)="edit(specialist)"
                >
                  Edit
                </button>
                <button
                  matButton
                  [attr.aria-label]="'Delete ' + specialist.name"
                  (click)="delete(specialist)"
                >
                  Delete
                </button>
              </div>
            </li>
          } @empty {
            <li class="py-4">There are no specialists yet.</li>
          }
        </ul>
      }
    </div>
  `,
})
export default class ManageSpecialists {
  private readonly api = inject(Api);
  private readonly cancellingChange = inject(CancellingChange);
  private readonly confirmation = inject(Confirmation);
  private readonly dialog = inject(MatDialog);
  private readonly notices = inject(Notices);
  private readonly organization = inject(ManagedOrganization);

  protected readonly specialists = httpResource<Specialist[]>(() =>
    this.api.url(`${this.organization.managePath()}/specialists`),
  );
  protected readonly services = httpResource<Service[]>(() =>
    this.api.url(`${this.organization.managePath()}/services`),
  );

  protected servicesOf(specialist: Specialist, services: readonly Service[]): string {
    const names = services
      .filter((service) => specialist.serviceIds.includes(service.id))
      .map((service) => service.name);
    return names.join(', ') || 'No services: customers cannot book them.';
  }

  protected async edit(specialist?: Specialist): Promise<void> {
    const dialog = this.dialog.open<SpecialistDialog, SpecialistDialogData, boolean>(
      SpecialistDialog,
      {
        data: {
          managePath: this.organization.managePath(),
          services: this.services.hasValue() ? this.services.value() : [],
          specialist,
        },
        width: '28rem',
      },
    );
    if (await firstValueFrom(dialog.afterClosed())) {
      this.specialists.reload();
    }
  }

  protected async delete(specialist: Specialist): Promise<void> {
    const isSure = await this.confirmation.ask({
      title: `Delete ${specialist.name}?`,
      text: 'This cannot be undone. To take them off the list for a while, make them inactive instead.',
      yes: 'Delete',
    });
    if (!isSure) {
      return;
    }
    try {
      const path = `${this.organization.managePath()}/specialists/${specialist.id}`;
      const isDeleted = await this.cancellingChange.run((cancelBookings) =>
        this.api.delete(`${path}?cancelBookings=${cancelBookings}`),
      );
      if (isDeleted) {
        this.notices.done(`${specialist.name} is deleted.`);
      }
    } catch (error) {
      this.notices.failed(error);
    }
    this.specialists.reload();
  }
}
