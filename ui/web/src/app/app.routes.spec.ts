import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { HomeOrganization } from './core/home-organization';

describe('The home page', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes)],
    });
  });

  async function openHome(): Promise<string> {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/');
    return router.url;
  }

  it('says how to book to someone new', async () => {
    expect(await openHome()).toBe('/');
  });

  it('is the page of the organization this browser remembers', async () => {
    TestBed.inject(HomeOrganization).remember('o1');

    expect(await openHome()).toBe('/organizations/o1');
  });

  it('comes first for someone who opens a calendar without an organization', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/home1');
    expect(router.url).toBe('/');
  });
});
