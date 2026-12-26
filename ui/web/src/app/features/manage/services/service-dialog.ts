import { Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, form, max, maxLength, min, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Api } from '../../../core/api';
import { Service } from '../../../core/booking-models';
import { money } from '../../../core/money';
import { FormErrors } from '../form-errors';
import { refusal } from '../refusal';

export interface ServiceDialogData {
  readonly managePath: string;
  // None for a new one.
  readonly service?: Service;
}

@Component({
  selector: 'app-service-dialog',
  imports: [
    FormErrors,
    FormField,
    FormRoot,
    MatButton,
    MatCheckbox,
    MatDialogModule,
    MatFormFieldModule,
    MatInput,
  ],
  template: `
    <form [formRoot]="form">
      <h2 mat-dialog-title>{{ service ? 'Edit service' : 'Add service' }}</h2>
      <mat-dialog-content class="flex flex-col gap-2">
        <mat-form-field>
          <mat-label>Name</mat-label>
          <input matInput [formField]="form.name" />
          <mat-error>{{ form.name().errors()[0]?.message }}</mat-error>
        </mat-form-field>
        @if (service) {
          <p class="text-sm">
            {{ service.durationMinutes }} min, {{ money(service) }}. These cannot change: for a new
            price, add a new service and make this one inactive.
          </p>
        } @else {
          <mat-form-field>
            <mat-label>Price (MDL)</mat-label>
            <input matInput type="number" step="0.01" [formField]="form.price" />
            <mat-error>{{ form.price().errors()[0]?.message }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Duration (minutes)</mat-label>
            <input matInput type="number" [formField]="form.durationMinutes" />
            <mat-error>{{ form.durationMinutes().errors()[0]?.message }}</mat-error>
          </mat-form-field>
        }
        <mat-checkbox [formField]="form.isDefault">
          Default: can be requested without choosing a specialist
        </mat-checkbox>
        @if (service) {
          <mat-checkbox [formField]="form.isActive">Active: customers can book it</mat-checkbox>
        }
        <app-form-errors [form]="form" />
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Back</button>
        <button matButton="filled" type="submit" [disabled]="form().submitting()">Save</button>
      </mat-dialog-actions>
    </form>
  `,
})
export class ServiceDialog {
  private readonly api = inject(Api);
  private readonly data = inject<ServiceDialogData>(MAT_DIALOG_DATA);
  private readonly dialog = inject<MatDialogRef<ServiceDialog, boolean>>(MatDialogRef);

  protected readonly money = money;
  protected readonly service = this.data.service;
  protected readonly form = form(
    signal({
      name: this.service?.name ?? '',
      price: this.service?.price ?? null,
      durationMinutes: this.service?.durationMinutes ?? 30,
      isDefault: this.service?.isDefault ?? false,
      isActive: this.service?.isActive ?? true,
    }),
    (path) => {
      required(path.name, { message: 'Enter a name.' });
      maxLength(path.name, 200, { message: 'At most 200 characters.' });
      required(path.price, { message: 'Enter a price.' });
      min(path.price, 0, { message: 'A price cannot be negative.' });
      required(path.durationMinutes, { message: 'Enter how long it takes.' });
      min(path.durationMinutes, 1, { message: 'At least 1 minute.' });
      max(path.durationMinutes, 24 * 60, { message: 'At most a day.' });
    },
    {
      submission: {
        action: (field) =>
          refusal(async () => {
            const { name, price, durationMinutes, isDefault, isActive } = field().value();
            const path = `${this.data.managePath}/services`;
            await (this.service
              ? this.api.put(`${path}/${this.service.id}`, { name, isDefault, isActive })
              : this.api.post(path, { name, price, durationMinutes, isDefault }));
            this.dialog.close(true);
          }),
      },
    },
  );
}
