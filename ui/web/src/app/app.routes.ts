import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Booking',
    loadComponent: () => import('./features/home/home'),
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
