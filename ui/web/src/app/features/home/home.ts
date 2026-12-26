import { Component } from '@angular/core';

// Only for a browser that has no Organization to open. It does not list them: they can be competitors.
@Component({
  selector: 'app-home',
  template: `
    <section class="mx-auto flex max-w-xl flex-col items-center gap-4 py-12 text-center">
      <h1>Book an appointment</h1>
      <p>
        Open the booking link of the place you want to visit, for example from its website. Next
        time this page takes you straight there.
      </p>
    </section>
  `,
})
export default class Home {}
