import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { firstValueFrom } from 'rxjs';
import { RuntimeConfigService } from '../../../core/runtime-config';
import { SimulatedCall } from './simulated-calls';

interface CallResult {
  readonly status: number;
  readonly body: string;
  readonly traceId: string | null;
}

@Component({
  selector: 'app-simulated-call-row',
  imports: [MatButton],
  host: { class: 'block py-4' },
  template: `
    <div class="flex items-start justify-between gap-4">
      <div class="min-w-0">
        <h3 class="text-base font-medium">{{ call().name }}</h3>
        <p class="text-sm text-on-surface-variant">
          {{ call().description }} Expected: {{ label(call().expected) }}.
        </p>
      </div>
      <button
        matButton="outlined"
        class="shrink-0"
        [disabled]="running()"
        [attr.aria-label]="'Run ' + call().name"
        (click)="run()"
      >
        {{ running() ? 'Running' : 'Run' }}
      </button>
    </div>
    <div aria-live="polite">
      @if (result(); as result) {
        <div class="mt-3 rounded bg-surface-container p-3 text-sm">
          @if (asExpected()) {
            <p class="text-sm font-medium text-primary">
              Got {{ label(result.status) }}, as expected
            </p>
          } @else {
            <p class="text-sm font-medium text-error">
              Got {{ label(result.status) }}, expected {{ label(call().expected) }}
            </p>
          }
          @if (result.traceId) {
            <p class="text-sm break-all">Trace: {{ result.traceId }}</p>
          }
          @if (result.body) {
            <pre class="mt-2 text-xs break-words whitespace-pre-wrap">{{ result.body }}</pre>
          }
        </div>
      }
    </div>
  `,
})
export class SimulatedCallRow {
  readonly call = input.required<SimulatedCall>();

  private readonly http = inject(HttpClient);
  private readonly config = inject(RuntimeConfigService).config;

  protected readonly running = signal(false);
  protected readonly result = signal<CallResult | null>(null);
  protected readonly asExpected = computed(() => this.result()?.status === this.call().expected);

  protected async run(): Promise<void> {
    this.running.set(true);
    this.result.set(null);
    try {
      let result = await this.send();
      for (let sent = 1; sent < (this.call().repeat ?? 1); sent++) {
        result = await this.send();
      }
      this.result.set(result);
    } finally {
      this.running.set(false);
    }
  }

  protected label(status: number): string {
    return status === 0 ? 'no response' : status.toString();
  }

  private async send(): Promise<CallResult> {
    const { method, path, body, contentType, timeoutMs } = this.call();
    try {
      const response = await firstValueFrom(
        this.http.request(method, (this.config()?.apiBasePath ?? '') + path, {
          body,
          headers: contentType ? { 'Content-Type': contentType } : {},
          observe: 'response',
          responseType: 'text',
          timeout: timeoutMs,
        }),
      );
      return toResult(response.status, response.body);
    } catch (error) {
      if (error instanceof HttpErrorResponse) {
        return toResult(error.status, error.error);
      }
      throw error;
    }
  }
}

// Read as text because not every error has a JSON body: a 429 or 502 from the BFF has none.
function toResult(status: number, body: unknown): CallResult {
  if (typeof body !== 'string') {
    return { status, body: '', traceId: null };
  }
  try {
    const json = JSON.parse(body) as { traceId?: string } | null;
    return {
      status,
      body: JSON.stringify(json, null, 2),
      // W3C format, 00-<trace>-<span>-01: the middle part is what a trace search takes.
      traceId: json?.traceId?.split('-')[1] ?? null,
    };
  } catch {
    return { status, body, traceId: null };
  }
}
