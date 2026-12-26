import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { HomeOrganization } from './core/home-organization';

const hasHomeOrganization: CanActivateFn = () =>
  inject(HomeOrganization).id() !== null || inject(Router).createUrlTree(['/']);

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Booking',
    canActivate: [
      () => {
        const id = inject(HomeOrganization).id();
        return id ? inject(Router).createUrlTree(['/organizations', id]) : true;
      },
    ],
    loadComponent: () => import('./features/home/home'),
  },
  // The same calendar page drawn by two libraries, to choose one from.
  {
    path: 'home1',
    title: 'Book | Booking',
    canActivate: [hasHomeOrganization],
    loadComponent: () => import('./features/home1/home1'),
  },
  {
    path: 'home2',
    title: 'Book | Booking',
    canActivate: [hasHomeOrganization],
    loadComponent: () => import('./features/home2/home2'),
  },
  {
    path: 'organizations/:organizationId',
    title: 'Book | Booking',
    loadComponent: () => import('./features/organization/organization'),
  },
  {
    path: '',
    loadComponent: () => import('./shared/components/signed-in-area'),
    children: [
      {
        path: 'bookings',
        title: 'My bookings | Booking',
        loadComponent: () => import('./features/bookings/bookings'),
      },
      {
        path: 'manage',
        title: 'Manage | Booking',
        loadComponent: () => import('./features/manage/organizations/organizations'),
      },
      {
        path: 'manage/:organizationId',
        loadComponent: () => import('./features/manage/organization/organization'),
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'week' },
          {
            path: 'week',
            title: 'Week | Booking',
            loadComponent: () => import('./features/manage/week/week'),
          },
          {
            path: 'specialists',
            title: 'Specialists | Booking',
            loadComponent: () => import('./features/manage/specialists/specialists'),
          },
          {
            path: 'services',
            title: 'Services | Booking',
            loadComponent: () => import('./features/manage/services/services'),
          },
          {
            path: 'details',
            title: 'Details | Booking',
            loadComponent: () => import('./features/manage/details/details'),
          },
        ],
      },
    ],
  },
  {
    path: 'admin/errors',
    title: 'Health and errors | Booking',
    loadComponent: () => import('./features/admin/errors/errors'),
  },
  {
    // Fails as a page does whose code cannot be downloaded, for example after a new deployment.
    path: 'admin/errors/broken-page',
    loadComponent: () => Promise.reject(new Error('Simulated page that fails to load.')),
  },
  {
    path: '**',
    title: 'Page not found | Booking',
    loadComponent: () => import('./features/not-found/not-found'),
  },
];
