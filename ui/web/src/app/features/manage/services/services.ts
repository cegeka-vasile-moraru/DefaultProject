import { httpResource } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { Api } from '../../../core/api';
import { Service } from '../../../core/booking-models';
import { money } from '../../../core/money';
import { Confirmation } from '../../../shared/components/confirm-dialog';
import { LoadState } from '../../../shared/components/load-state';
import { Notices } from '../../../shared/components/notices';
import { ManagedOrganization } from '../managed-organization';
import { ServiceDialog, ServiceDialogData } from './service-dialog';

@Component({
  selector: 'app-manage-services',
  imports: [LoadState, MatButton],
  template: `
    <div class="flex flex-col gap-4 py-4">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <p class="max-w-2xl">
          A default service can be requested before the hours of a week are confirmed, without
          choosing a specialist.
        </p>
        <button matButton="filled" (click)="edit()">Add service</button>
      </div>
      @if (services.hasValue()) {
        <ul class="divide-y divide-outline-variant">
          @for (service of services.value(); track service.id) {
            <li class="flex flex-wrap items-center justify-between gap-4 py-4">
              <div>
                <h2 class="text-base font-medium">{{ service.name }}</h2>
                <p class="text-sm text-on-surface-variant">{{ describe(service) }}</p>
              </div>
              <div class="flex gap-2">
                <button
                  matButton="outlined"
                  [attr.aria-label]="'Edit ' + service.name"
                  (click)="edit(service)"
                >
                  Edit
                </button>
                <button
                  matButton
                  [attr.aria-label]="'Delete ' + service.name"
                  (click)="delete(service)"
                >
                  Delete
                </button>
              </div>
            </li>
          } @empty {
            <li class="py-4">There are no services yet. Customers need at least one to book.</li>
          }
        </ul>
      } @else {
        <app-load-state [resource]="services" />
      }
    </div>
  `,
})
export default class ManageServices {
  private readonly api = inject(Api);
  private readonly confirmation = inject(Confirmation);
  private readonly dialog = inject(MatDialog);
  private readonly notices = inject(Notices);
  private readonly organization = inject(ManagedOrganization);

  protected readonly services = httpResource<Service[]>(() =>
    this.api.url(`${this.organization.managePath()}/services`),
  );

  protected describe(service: Service): string {
    return [
      `${service.durationMinutes} min`,
      money(service),
      ...(service.isDefault ? ['default'] : []),
      ...(service.isActive ? [] : ['inactive']),
    ].join(', ');
  }

  protected async edit(service?: Service): Promise<void> {
    const dialog = this.dialog.open<ServiceDialog, ServiceDialogData, boolean>(ServiceDialog, {
      data: { managePath: this.organization.managePath(), service },
      width: '28rem',
    });
    if (await firstValueFrom(dialog.afterClosed())) {
      this.services.reload();
    }
  }

  protected async delete(service: Service): Promise<void> {
    const isSure = await this.confirmation.ask({
      title: `Delete ${service.name}?`,
      text: 'Nobody can book it any more. The bookings it already has stay. This cannot be undone.',
      yes: 'Delete',
    });
    if (!isSure) {
      return;
    }
    try {
      await this.api.delete(`${this.organization.managePath()}/services/${service.id}`);
      this.notices.done(`${service.name} is deleted.`);
    } catch (error) {
      this.notices.failed(error);
    }
    this.services.reload();
  }
}
