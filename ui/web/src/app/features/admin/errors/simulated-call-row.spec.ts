import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RuntimeConfigService } from '../../../core/runtime-config';
import { SimulatedCallRow } from './simulated-call-row';
import { SimulatedCall } from './simulated-calls';

describe('SimulatedCallRow', () => {
  const conflict: SimulatedCall = {
    name: 'Conflict',
    description: '',
    expected: 409,
    method: 'POST',
    path: '/admin/errors',
    body: '{}',
    contentType: 'application/json',
  };
  const problem = JSON.stringify({ status: 409, traceId: '00-abc123-def456-01' });

  let fixture: ComponentFixture<SimulatedCallRow>;
  let backend: HttpTestingController;

  const run = (call: SimulatedCall) => {
    fixture.componentRef.setInput('call', call);
    fixture.detectChanges();
    element().querySelector('button')!.click();
  };
  const element = () => fixture.nativeElement as HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: RuntimeConfigService,
          useValue: { config: signal({ environment: 'Test', apiBasePath: '/api', features: {} }) },
        },
      ],
    });
    fixture = TestBed.createComponent(SimulatedCallRow);
    backend = TestBed.inject(HttpTestingController);
  });

  it('shows the expected error with its trace id', async () => {
    run(conflict);
    backend.expectOne('/api/admin/errors').flush(problem, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();

    expect(element().textContent).toContain('Got 409, as expected');
    expect(element().textContent).toContain('Trace: abc123');
  });

  it('says so when another status comes back', async () => {
    run(conflict);
    backend.expectOne('/api/admin/errors').flush('', { status: 500, statusText: 'Error' });
    await fixture.whenStable();

    expect(element().textContent).toContain('Got 500, expected 409');
  });

  it('shows the last answer of a repeated call', async () => {
    run({ ...conflict, expected: 429, repeat: 2 });
    backend.expectOne('/api/admin/errors').flush('');
    await vi.waitFor(() =>
      backend.expectOne('/api/admin/errors').flush('', { status: 429, statusText: 'Limited' }),
    );

    await vi.waitFor(() => expect(element().textContent).toContain('Got 429, as expected'));
  });
});
