import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { problemMessage } from '../../core/problem';

// Says at the bottom of the page how a change went.
@Injectable({ providedIn: 'root' })
export class Notices {
  private readonly snackBar = inject(MatSnackBar);

  done(message: string): void {
    this.snackBar.open(message, undefined, { duration: 4000 });
  }

  // Stays until it is dismissed: nothing else on the page says that the change did not happen.
  failed(error: unknown): void {
    this.snackBar.open(problemMessage(error), 'Dismiss');
  }
}
