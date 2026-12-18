import { HttpInterceptorFn } from '@angular/common/http';

export const CORRELATION_ID_HEADER = 'X-Correlation-Id';

// One id per request, so a browser call can be found in the API's traces and logs.
export const correlationIdInterceptor: HttpInterceptorFn = (req, next) =>
  next(
    req.headers.has(CORRELATION_ID_HEADER)
      ? req
      : req.clone({ setHeaders: { [CORRELATION_ID_HEADER]: crypto.randomUUID() } }),
  );
