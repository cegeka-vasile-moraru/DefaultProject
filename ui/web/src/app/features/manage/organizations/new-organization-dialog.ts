import { Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, form, maxLength, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Router } from '@angular/router';
import { Api } from '../../../core/api';
import { FormErrors } from '../form-errors';
import { refusal } from '../refusal';

@Component({
  selector: 'app-new-organization-dialog',
  imports: [
    FormErrors,
    FormField,
    FormRoot,
    MatButton,
    MatDialogModule,
    MatFormFieldModule,
    MatInput,
  ],
  template: `
    <form [formRoot]="form">
      <h2 mat-dialog-title>New organization</h2>
      <mat-dialog-content>
        <mat-form-field class="w-full">
          <mat-label>Name</mat-label>
          <input matInput [formField]="form.name" />
          <mat-hint>Address, contacts and colors come next.</mat-hint>
          <mat-error>{{ form.name().errors()[0]?.message }}</mat-error>
        </mat-form-field>
        <app-form-errors [form]="form" />
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton type="button" mat-dialog-close>Back</button>
        <button matButton="filled" type="submit" [disabled]="form().submitting()">Create</button>
      </mat-dialog-actions>
    </form>
  `,
})
export class NewOrganizationDialog {
  private readonly api = inject(Api);
  private readonly dialog = inject<MatDialogRef<NewOrganizationDialog>>(MatDialogRef);
  private readonly router = inject(Router);

  protected readonly form = form(
    signal({ name: '' }),
    (path) => {
      required(path.name, { message: 'Enter a name.' });
      maxLength(path.name, 200, { message: 'At most 200 characters.' });
    },
    {
      submission: {
        action: (field) =>
          refusal(async () => {
            const { organizationId } = await this.api.post<{ organizationId: string }>(
              '/organizations',
              field().value(),
            );
            this.dialog.close();
            await this.router.navigate(['/manage', organizationId, 'details']);
          }),
      },
    },
  );
}
