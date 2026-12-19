import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Booking',
    loadComponent: () => import('./features/home/home'),
  },
  {
    path: '**',
    title: 'Page not found | Booking',
    loadComponent: () => import('./features/not-found/not-found'),
  },
];
