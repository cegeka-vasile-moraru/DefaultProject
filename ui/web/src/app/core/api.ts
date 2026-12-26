import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { RuntimeConfigService } from './runtime-config';

// Changes go through here. Pages read with httpResource, on an address from url().
@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RuntimeConfigService).config;

  url(path: string): string {
    return (this.config()?.apiBasePath ?? '') + path;
  }

  post<T = void>(path: string, body: unknown = null): Promise<T> {
    return firstValueFrom(this.http.post<T>(this.url(path), body));
  }

  put(path: string, body: unknown): Promise<void> {
    return firstValueFrom(this.http.put<void>(this.url(path), body));
  }

  delete(path: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(this.url(path)));
  }
}
