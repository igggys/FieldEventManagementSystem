import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { environment } from '../../environments/environment.development';
import { Authentication } from './authentication';

export const authenticationInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(Authentication).session()?.accessToken;
  if (!token || request.url === `${environment.apiUrl}${environment.loginPath}`) {
    return next(request);
  }

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
