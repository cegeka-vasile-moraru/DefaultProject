import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CORRELATION_ID_HEADER, correlationIdInterceptor } from './correlation-id.interceptor';

describe('correlationIdInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([correlationIdInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  it('adds a new correlation id to each request', () => {
    http.get('/api/a').subscribe();
    http.get('/api/b').subscribe();

    const [a, b] = [backend.expectOne('/api/a'), backend.expectOne('/api/b')];
    const idA = a.request.headers.get(CORRELATION_ID_HEADER);
    const idB = b.request.headers.get(CORRELATION_ID_HEADER);

    expect(idA).toMatch(/^[0-9a-f-]{36}$/);
    expect(idB).toMatch(/^[0-9a-f-]{36}$/);
    expect(idA).not.toEqual(idB);
  });

  it('keeps a correlation id the caller already set', () => {
    http.get('/api/a', { headers: { [CORRELATION_ID_HEADER]: 'given' } }).subscribe();

    expect(backend.expectOne('/api/a').request.headers.get(CORRELATION_ID_HEADER)).toBe('given');
  });
});
