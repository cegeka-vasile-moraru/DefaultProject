import { Component, computed, input, linkedSignal } from '@angular/core';
import { Organization } from '../../core/booking-models';

// The logo, or the first letter in the Organization's colors when there is none or it does not load.
@Component({
  selector: 'app-organization-logo',
  host: { class: 'block size-14 shrink-0', 'aria-hidden': 'true' },
  template: `
    @if (logo(); as logo) {
      <img
        [src]="logo"
        alt=""
        referrerpolicy="no-referrer"
        class="size-full rounded-xl object-contain"
        (error)="showLetter()"
      />
    } @else {
      <span
        class="flex size-full items-center justify-center rounded-xl text-2xl font-medium"
        [class]="organization().primaryColor ? '' : 'bg-primary text-on-primary'"
        [style.background-color]="organization().primaryColor"
        [style.color]="letterColor()"
      >
        {{ organization().name.charAt(0) }}
      </span>
    }
  `,
})
export class OrganizationLogo {
  readonly organization = input.required<Organization>();

  protected readonly logo = linkedSignal(() => this.organization().logoLink);
  protected readonly letterColor = computed(() => {
    const { primaryColor, accentColor } = this.organization();
    return primaryColor && (accentColor ?? (isLight(primaryColor) ? '#000' : '#fff'));
  });

  protected showLetter(): void {
    this.logo.set(null);
  }
}

// '#rrggbb', by how bright the eye sees each part.
function isLight(color: string): boolean {
  const [red, green, blue] = [1, 3, 5].map((at) => parseInt(color.slice(at, at + 2), 16));
  return red * 0.299 + green * 0.587 + blue * 0.114 > 150;
}
