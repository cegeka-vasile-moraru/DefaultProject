import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-nav-bar-brand',
  imports: [RouterLink],
  template: `<a routerLink="/" class="text-xl font-medium text-primary">Booking</a>`,
})
export class NavBarBrand {}
