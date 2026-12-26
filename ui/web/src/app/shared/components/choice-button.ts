import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-choice-button',
  template: `
    <button
      type="button"
      class="flex w-full cursor-pointer flex-col items-start rounded-xl border p-4 text-left {{
        chosen()
          ? 'border-primary bg-primary-container text-on-primary-container'
          : 'border-outline-variant hover:bg-surface-container'
      }}"
      [attr.aria-pressed]="chosen()"
      (click)="choose.emit()"
    >
      <span class="font-medium">{{ label() }}</span>
      @if (detail()) {
        <span class="text-sm">{{ detail() }}</span>
      }
    </button>
  `,
})
export class ChoiceButton {
  readonly label = input.required<string>();
  readonly detail = input<string>();
  readonly chosen = input(false);
  readonly choose = output();
}
