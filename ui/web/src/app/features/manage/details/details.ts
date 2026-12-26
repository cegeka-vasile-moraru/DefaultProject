import { Component, inject, linkedSignal } from '@angular/core';
import {
  FormField,
  FormRoot,
  email,
  form,
  maxLength,
  pattern,
  required,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatCheckbox } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { Router } from '@angular/router';
import { Api } from '../../../core/api';
import { Confirmation } from '../../../shared/components/confirm-dialog';
import { Notices } from '../../../shared/components/notices';
import { CancellingChange } from '../cancelling-change';
import { FormErrors } from '../form-errors';
import { ManagedOrganization } from '../managed-organization';
import { refusal } from '../refusal';

const HEX_COLOR = /^#[0-9a-f]{6}$/i;
const WEB_ADDRESS = /^https?:\/\/\S+$/i;

@Component({
  selector: 'app-manage-details',
  imports: [FormErrors, FormField, FormRoot, MatButton, MatCheckbox, MatFormFieldModule, MatInput],
  template: `
    <div class="flex flex-col gap-10 py-4">
      <form [formRoot]="form" class="flex max-w-2xl flex-col gap-2">
        <mat-form-field>
          <mat-label>Name</mat-label>
          <input matInput [formField]="form.name" />
          <mat-error>{{ form.name().errors()[0]?.message }}</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Address</mat-label>
          <input matInput [formField]="form.address" />
          <mat-error>{{ form.address().errors()[0]?.message }}</mat-error>
        </mat-form-field>
        <div class="grid gap-x-4 gap-y-2 sm:grid-cols-2">
          <mat-form-field>
            <mat-label>Phone</mat-label>
            <input matInput type="tel" [formField]="form.phone" />
            <mat-error>{{ form.phone().errors()[0]?.message }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Email</mat-label>
            <input matInput type="email" [formField]="form.email" />
            <mat-error>{{ form.email().errors()[0]?.message }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Website</mat-label>
            <input matInput type="url" [formField]="form.website" />
            <mat-error>{{ form.website().errors()[0]?.message }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Link to the logo</mat-label>
            <input matInput type="url" [formField]="form.logoLink" />
            <mat-error>{{ form.logoLink().errors()[0]?.message }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Main color</mat-label>
            <input matInput placeholder="#AA3355" [formField]="form.primaryColor" />
            <mat-error>{{ form.primaryColor().errors()[0]?.message }}</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Second color</mat-label>
            <input matInput placeholder="#FFFFFF" [formField]="form.accentColor" />
            <mat-error>{{ form.accentColor().errors()[0]?.message }}</mat-error>
          </mat-form-field>
        </div>
        <fieldset class="flex flex-col">
          <legend class="font-medium">Customers choose when they book</legend>
          <mat-checkbox [formField]="form.showsServices">
            The service: if not, they get your default one
          </mat-checkbox>
          <mat-checkbox [formField]="form.showsSpecialists">
            The specialist: if not, they get whoever is free
          </mat-checkbox>
        </fieldset>
        <mat-checkbox [formField]="form.isActive">
          Active: customers can find and book it
        </mat-checkbox>
        <app-form-errors [form]="form" />
        <button
          matButton="filled"
          type="submit"
          class="self-start"
          [disabled]="form().submitting()"
        >
          Save
        </button>
      </form>

      <section class="flex flex-col items-start gap-3">
        <h2 class="text-xl">Delete this organization</h2>
        <p class="max-w-2xl">
          It cannot be undone. To close it for a while, make it inactive instead, and keep the
          address of this page: an inactive organization is not in the list.
        </p>
        <button matButton="outlined" class="text-error" (click)="delete()">
          Delete the organization
        </button>
      </section>
    </div>
  `,
})
export default class ManageDetails {
  private readonly api = inject(Api);
  private readonly cancellingChange = inject(CancellingChange);
  private readonly confirmation = inject(Confirmation);
  private readonly notices = inject(Notices);
  private readonly organization = inject(ManagedOrganization);
  private readonly router = inject(Router);

  // The form has empty text where the API has null.
  private readonly model = linkedSignal(() => {
    const { profile } = this.organization;
    const saved = profile.hasValue() ? profile.value() : undefined;
    return {
      name: saved?.name ?? '',
      address: saved?.address ?? '',
      phone: saved?.phone ?? '',
      email: saved?.email ?? '',
      website: saved?.website ?? '',
      logoLink: saved?.logoLink ?? '',
      primaryColor: saved?.primaryColor ?? '',
      accentColor: saved?.accentColor ?? '',
      showsServices: saved?.showsServices ?? true,
      showsSpecialists: saved?.showsSpecialists ?? true,
      isActive: saved?.isActive ?? true,
    };
  });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.name, { message: 'Enter a name.' });
      maxLength(path.name, 200, { message: 'At most 200 characters.' });
      maxLength(path.address, 500, { message: 'At most 500 characters.' });
      maxLength(path.phone, 50, { message: 'At most 50 characters.' });
      email(path.email, { message: 'Enter an email address, like salon@example.com.' });
      for (const link of [path.website, path.logoLink]) {
        pattern(link, WEB_ADDRESS, { message: 'Enter an address that starts with https://' });
      }
      for (const color of [path.primaryColor, path.accentColor]) {
        pattern(color, HEX_COLOR, { message: 'Enter a color like #AA3355.' });
      }
    },
    { submission: { action: () => refusal(() => this.save()) } },
  );

  protected async delete(): Promise<void> {
    const { name } = this.model();
    const isSure = await this.confirmation.ask({
      title: `Delete ${name}?`,
      text: 'Its specialists, services and hours go with it. This cannot be undone.',
      yes: 'Delete',
    });
    if (!isSure) {
      return;
    }
    try {
      const isDeleted = await this.cancellingChange.run((cancelBookings) =>
        this.api.delete(`${this.organization.managePath()}?cancelBookings=${cancelBookings}`),
      );
      if (isDeleted) {
        this.notices.done(`${name} is deleted.`);
        await this.router.navigateByUrl('/manage');
      }
    } catch (error) {
      this.notices.failed(error);
    }
  }

  private async save(): Promise<void> {
    const profile = Object.fromEntries(
      Object.entries(this.model()).map(([key, value]) => [key, value === '' ? null : value]),
    );
    const isSaved = await this.cancellingChange.run((cancelBookings) =>
      this.api.put(this.organization.managePath(), { ...profile, cancelBookings }),
    );
    if (isSaved) {
      this.notices.done('Saved.');
      this.organization.profile.reload();
    }
  }
}
