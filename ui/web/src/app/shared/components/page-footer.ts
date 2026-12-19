import { Component, inject } from '@angular/core';
import { RuntimeConfigService } from '../../core/runtime-config';

@Component({
  selector: 'app-page-footer',
  template: `
    <footer class="bg-surface-container px-5 py-3 text-sm text-on-surface-variant">
      Environment: {{ config()?.environment ?? 'unknown' }}
    </footer>
  `,
})
export class PageFooter {
  protected readonly config = inject(RuntimeConfigService).config;
}
