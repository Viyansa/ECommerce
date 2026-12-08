import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { TokenService } from '../services/token.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const tokens = inject(TokenService);
  const router = inject(Router);
  const token = tokens.getToken();
  const isAuthEndpoint = request.url.includes('/api/Auth/');

  const authenticatedRequest = token && !isAuthEndpoint
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authenticatedRequest).pipe(
    catchError((error: unknown) => {
      if (
        typeof error === 'object'
        && error !== null
        && 'status' in error
        && error.status === 401
        && !isAuthEndpoint
      ) {
        tokens.remove();
        void router.navigate(['/login']);
      }
      return throwError(() => error);
    }),
  );
};
