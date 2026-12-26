import { Component, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-nav-bar-tab',
  imports: [MatButton, RouterLink, RouterLinkActive],
  template: `
    <a
      matButton
      [routerLink]="path()"
      routerLinkActive="bg-primary/10"
      [routerLinkActiveOptions]="{ exact: path() === '/' }"
      ariaCurrentWhenActive="page"
    >
      {{ label() }}
    </a>
  `,
})
export class NavBarTab {
  readonly path = input.required<string>();
  readonly label = input.required<string>();
}
