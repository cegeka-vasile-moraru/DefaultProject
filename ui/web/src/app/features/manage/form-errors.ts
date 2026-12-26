import { Component, input } from '@angular/core';
import { FieldTree } from '@angular/forms/signals';

// The errors of the form as a whole, which is where refusal() puts them. A field shows its own.
@Component({
  selector: 'app-form-errors',
  host: { role: 'alert', class: 'block' },
  template: `
    @for (error of form()().errors(); track error) {
      <p class="mt-3 text-error">{{ error.message }}</p>
    }
  `,
})
export class FormErrors {
  readonly form = input.required<FieldTree<unknown>>();
}
