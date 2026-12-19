import { Component } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  imports: [MatButton, RouterLink],
  template: `
    <section class="flex flex-col items-center gap-4 py-12 text-center">
      <p class="text-5xl font-bold text-error">404</p>
      <h1>Page not found</h1>
      <p>Sorry, the page you are looking for does not exist.</p>
      <a matButton="filled" routerLink="/">Go to Home</a>
    </section>
  `,
})
export default class NotFound {}
