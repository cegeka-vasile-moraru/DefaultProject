import { Component, computed, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { isWorthRetrying, problemMessage } from '../../core/problem';

interface Loadable {
  error(): Error | undefined;
  reload(): boolean;
}

// Instead of a resource that has no value: it is loading, or it failed.
@Component({
  selector: 'app-load-state',
  imports: [MatButton, MatProgressBar],
  host: { class: 'block' },
  template: `
    @if (message(); as message) {
      <div
        role="alert"
        class="flex flex-wrap items-center gap-4 rounded-lg bg-surface-container p-4"
      >
        <p>{{ message }}</p>
        @if (canRetry()) {
          <button matButton="outlined" (click)="resource().reload()">Try again</button>
        }
      </div>
    } @else {
      <mat-progress-bar mode="indeterminate" aria-label="Loading" />
    }
  `,
})
export class LoadState {
  readonly resource = input.required<Loadable>();

  protected readonly message = computed(() => {
    const error = this.resource().error();
    return error ? problemMessage(error) : null;
  });
  protected readonly canRetry = computed(() => isWorthRetrying(this.resource().error()));
}
