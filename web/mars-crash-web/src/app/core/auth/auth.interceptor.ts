// src/app/core/auth/auth.interceptor.ts
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);

  if (req.url.includes('/api/auth/login') || req.url.includes('/api/auth/register') ||
      req.url.includes('/api/auth/verify-otp') || req.url.includes('/api/auth/refresh')) {
    return next(req);
  }

  const token = auth.accessToken();
  const authedReq = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(authedReq).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401 && auth.refreshToken()) {
        return from(auth.tryRefresh()).pipe(
          switchMap(newToken => {
            if (!newToken) return throwError(() => err);
            return next(req.clone({ setHeaders: { Authorization: `Bearer ${newToken}` } }));
          })
        );
      }
      return throwError(() => err);
    })
  );
};