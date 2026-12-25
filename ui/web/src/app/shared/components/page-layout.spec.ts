import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RuntimeConfigService } from '../../core/runtime-config';
import { SessionService } from '../../core/session';
import { PageLayout } from './page-layout';

describe('PageLayout', () => {
  async function render(session: {
    signedIn: boolean;
    name: string | null;
    ended: boolean;
  }): Promise<HTMLElement> {
    await TestBed.configureTestingModule({
      imports: [PageLayout],
      providers: [
        provideRouter([]),
        {
          provide: RuntimeConfigService,
          useValue: { config: signal({ environment: 'Test', apiBasePath: '/api', features: {} }) },
        },
        {
          provide: SessionService,
          useValue: {
            signedIn: signal(session.signedIn),
            name: signal(session.name),
            ended: signal(session.ended),
            signInUrl: signal('/api/auth/login?returnUrl=%2F'),
          },
        },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(PageLayout);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('offers an anonymous visitor to sign in', async () => {
    const page = await render({ signedIn: false, name: null, ended: false });

    expect(page.querySelector('a[href^="/api/auth/login"]')?.textContent).toContain('Sign in');
    expect(page.querySelector('form')).toBeNull();
    expect(page.querySelector('[role=alert]')).toBeNull();
  });

  it('shows who is signed in and signs out with a form post', async () => {
    const page = await render({ signedIn: true, name: 'Ana', ended: false });

    const form = page.querySelector('form');
    expect(page.textContent).toContain('Ana');
    expect(form?.getAttribute('method')).toBe('post');
    expect(form?.getAttribute('action')).toBe('/api/auth/logout');
    expect(page.querySelector('a[href^="/api/auth/login"]')).toBeNull();
  });

  it('says so when the session ended', async () => {
    const page = await render({ signedIn: false, name: null, ended: true });

    expect(page.querySelector('[role=alert]')?.textContent).toContain('Your session ended');
  });
});
