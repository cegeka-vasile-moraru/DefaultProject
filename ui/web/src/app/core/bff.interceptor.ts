import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { tap } from 'rxjs';
import { SessionService } from './session';

// The BFF refuses a call without this header: another site cannot send it.
export const CSRF_HEADER = 'X-CSRF';

export const bffInterceptor: HttpInterceptorFn = (req, next) => {
  const session = inject(SessionService);
  return next(req.clone({ setHeaders: { [CSRF_HEADER]: '1' } })).pipe(
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          session.expire();
        }
      },
    }),
  );
};
