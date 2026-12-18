import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface RuntimeConfig {
  environment: string;
  apiBasePath: string;
  features: Record<string, boolean>;
}

// Loaded once before the app starts, from the BFF, so one built bundle runs in every environment.
@Injectable({ providedIn: 'root' })
export class RuntimeConfigService {
  private readonly http = inject(HttpClient);
  private readonly state = signal<RuntimeConfig | null>(null);

  readonly config = this.state.asReadonly();

  async load(): Promise<void> {
    this.state.set(await firstValueFrom(this.http.get<RuntimeConfig>('/api/config')));
  }
}
