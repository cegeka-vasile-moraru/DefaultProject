export interface NavItem {
  readonly path: string;
  readonly label: string;
}

// One list for the desktop bar and the mobile menu, so the two can't drift apart.
export const NAV_ITEMS: readonly NavItem[] = [
  { path: '/', label: 'Home' },
  { path: '/bookings', label: 'My bookings' },
  { path: '/manage', label: 'Manage' },
  { path: '/admin/errors', label: 'Admin' },
];
