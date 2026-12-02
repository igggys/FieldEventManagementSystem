import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment.development';
import { Authentication } from './authentication';

export const authenticationInterceptor: HttpInterceptorFn = (request, next) => {
  const authentication = inject(Authentication);
  const loginUrl = `${environment.apiUrl}${environment.loginPath}`;
  if (request.url === loginUrl) {
    return next(request);
  }

  if (!authentication.ensureValid()) {
    return throwError(
      () => new HttpErrorResponse({ status: 401, statusText: 'Unauthorized', url: request.url }),
    );
  }

  const token = authentication.session()?.accessToken;
  const authorized = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401) {
        authentication.logout();
      }

      return throwError(() => error);
    }),
  );
};
