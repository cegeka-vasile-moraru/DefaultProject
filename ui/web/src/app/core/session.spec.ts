import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { CSRF_HEADER, bffInterceptor } from './bff.interceptor';
import { SessionService } from './session';

@Component({ template: '' })
class Page {}

describe('SessionService', () => {
  let session: SessionService;
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'bookings', component: Page }]),
        provideHttpClient(withInterceptors([bffInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    session = TestBed.inject(SessionService);
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  async function loadAs(user: { signedIn: boolean; name: string | null }): Promise<void> {
    const loaded = session.load();
    backend.expectOne('/api/auth/me').flush(user);
    await loaded;
  }

  function refuse(status: number): void {
    http.get('/api/bookings/1').subscribe({ error: () => undefined });
    backend.expectOne('/api/bookings/1').flush('', { status, statusText: 'Refused' });
  }

  it('knows who the BFF says is signed in', async () => {
    await loadAs({ signedIn: true, name: 'Ana' });

    expect(session.signedIn()).toBe(true);
    expect(session.name()).toBe('Ana');
  });

  it('sends the CSRF header with every call', () => {
    http.get('/api/bookings/1').subscribe();

    expect(backend.expectOne('/api/bookings/1').request.headers.get(CSRF_HEADER)).toBe('1');
  });

  it('ends when a call answers 401', async () => {
    await loadAs({ signedIn: true, name: 'Ana' });

    refuse(401);

    expect(session.signedIn()).toBe(false);
    expect(session.ended()).toBe(true);
  });

  it('does not end when a call answers 403', async () => {
    await loadAs({ signedIn: true, name: 'Ana' });

    refuse(403);

    expect(session.signedIn()).toBe(true);
    expect(session.ended()).toBe(false);
  });

  it('has nothing to end for an anonymous visitor', async () => {
    await loadAs({ signedIn: false, name: null });

    refuse(401);

    expect(session.ended()).toBe(false);
  });

  it('comes back to the current page after signing in', async () => {
    await TestBed.inject(Router).navigateByUrl('/bookings?day=1');

    expect(session.signInUrl()).toBe('/api/auth/login?returnUrl=%2Fbookings%3Fday%3D1');
  });
});
