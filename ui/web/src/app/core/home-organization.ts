import { Injectable } from '@angular/core';

const KEY = 'booking.homeOrganizationId';

// The Organization whose page is this browser's home: the last one opened here, usually through a link on its own site.
// Kept in the browser, so it works before signing in. A browser that blocks storage throws on every use of it; there
// the home stays the page for someone new.
@Injectable({ providedIn: 'root' })
export class HomeOrganization {
  id(): string | null {
    try {
      return localStorage.getItem(KEY);
    } catch {
      return null;
    }
  }

  remember(id: string): void {
    try {
      localStorage.setItem(KEY, id);
    } catch {
      // See above.
    }
  }

  forget(id: string): void {
    if (this.id() === id) {
      localStorage.removeItem(KEY);
    }
  }
}
