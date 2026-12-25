import { Component } from '@angular/core';
import { NavBarBrand } from '../nav-bar-brand';
import { NAV_ITEMS } from '../nav-items';
import { SessionMenu } from '../session-menu';
import { NavBarTab } from './nav-bar-tab';

@Component({
  selector: 'app-nav-bar',
  imports: [NavBarBrand, NavBarTab, SessionMenu],
  host: { class: 'h-16 items-center gap-6 px-5' },
  template: `
    <app-nav-bar-brand />
    <nav aria-label="Main" class="flex gap-1">
      @for (item of items; track item.path) {
        <app-nav-bar-tab [path]="item.path" [label]="item.label" />
      }
    </nav>
    <app-session-menu class="ml-auto" />
  `,
})
export class NavBar {
  protected readonly items = NAV_ITEMS;
}
