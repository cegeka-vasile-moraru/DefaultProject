import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { RuntimeConfigService } from './core/runtime-config';
import { signal } from '@angular/core';

describe('App', () => {
  it('shows the environment from the runtime config', async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        {
          provide: RuntimeConfigService,
          useValue: { config: signal({ environment: 'Test', apiBasePath: '/api', features: {} }) },
        },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Booking');
    expect(text).toContain('Environment: Test');
  });
});
