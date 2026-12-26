import { Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, form, maxLength, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Api } from '../../../core/api';
import { Service, Specialist } from '../../../core/booking-models';
import { CancellingChange } from '../cancelling-change';
import { FormErrors } from '../form-errors';
import { refusal } from '../refusal';

export interface SpecialistDialogData {
  readonly managePath: string;
  readonly services: readonly Service[];
  // None for a new one.
  readonly specialist?: Specialist;
}

@Component({
  selector: 'app-specialist-dialog',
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
      <h2 mat-dialog-title>{{ specialist ? 'Edit specialist' : 'Add specialist' }}</h2>
      <mat-dialog-content class="flex flex-col gap-2">
        <mat-form-field>
          <mat-label>Name</mat-label>
          <input matInput [formField]="form.name" />
          <mat-error>{{ form.name().errors()[0]?.message }}</mat-error>
        </mat-form-field>
        <fieldset class="flex flex-col">
          <legend class="font-medium">Services they perform</legend>
          @for (service of services; track service.id; let index = $index) {
            <mat-checkbox [formField]="form.performs[index]">{{ service.name }}</mat-checkbox>
          } @empty {
            <p class="text-sm">Add services first, then choose them here.</p>
          }
        </fieldset>
        @if (specialist) {
          <mat-checkbox [formField]="form.isActive">Active: customers can book them</mat-checkbox>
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
export class SpecialistDialog {
  private readonly api = inject(Api);
  private readonly cancellingChange = inject(CancellingChange);
  private readonly data = inject<SpecialistDialogData>(MAT_DIALOG_DATA);
  private readonly dialog = inject<MatDialogRef<SpecialistDialog, boolean>>(MatDialogRef);

  protected readonly services = this.data.services;
  protected readonly specialist = this.data.specialist;
  private readonly model = signal({
    name: this.specialist?.name ?? '',
    // One for each of the services, in their order.
    performs: this.services.map(({ id }) => this.specialist?.serviceIds.includes(id) ?? false),
    isActive: this.specialist?.isActive ?? true,
  });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.name, { message: 'Enter a name.' });
      maxLength(path.name, 200, { message: 'At most 200 characters.' });
    },
    { submission: { action: () => refusal(() => this.save()) } },
  );

  private async save(): Promise<void> {
    const { name, performs, isActive } = this.model();
    const serviceIds = this.services.filter((_, index) => performs[index]).map(({ id }) => id);
    const path = `${this.data.managePath}/specialists`;
    if (!this.specialist) {
      await this.api.post(path, { name, serviceIds });
      this.dialog.close(true);
      return;
    }
    const { id } = this.specialist;
    const isSaved = await this.cancellingChange.run((cancelBookings) =>
      this.api.put(`${path}/${id}`, { name, serviceIds, isActive, cancelBookings }),
    );
    if (isSaved) {
      this.dialog.close(true);
    }
  }
}
