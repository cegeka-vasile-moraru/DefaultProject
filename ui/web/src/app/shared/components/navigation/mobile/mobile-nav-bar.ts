import { Component } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { NavBarBrand } from '../nav-bar-brand';
import { NAV_ITEMS } from '../nav-items';
import { SessionMenu } from '../session-menu';

@Component({
  selector: 'app-mobile-nav-bar',
  imports: [
    MatIconButton,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    NavBarBrand,
    RouterLink,
    RouterLinkActive,
    SessionMenu,
  ],
  host: { class: 'h-14 items-center gap-2 px-5' },
  template: `
    <app-nav-bar-brand />
    <app-session-menu class="ml-auto" />
    <nav aria-label="Main">
      <button matIconButton [matMenuTriggerFor]="menu" aria-label="Open menu">
        <!-- Inline SVG rather than an icon font, so the app loads nothing from a CDN. -->
        <svg viewBox="0 0 24 24" width="24" height="24" fill="currentColor" aria-hidden="true">
          <path d="M3 18h18v-2H3v2zm0-5h18v-2H3v2zm0-7v2h18V6H3z" />
        </svg>
      </button>
      <mat-menu #menu="matMenu">
        @for (item of items; track item.path) {
          <a
            mat-menu-item
            [routerLink]="item.path"
            routerLinkActive="bg-primary/10"
            [routerLinkActiveOptions]="{ exact: item.path === '/' }"
            ariaCurrentWhenActive="page"
          >
            {{ item.label }}
          </a>
        }
      </mat-menu>
    </nav>
  `,
})
export class MobileNavBar {
  protected readonly items = NAV_ITEMS;
}
