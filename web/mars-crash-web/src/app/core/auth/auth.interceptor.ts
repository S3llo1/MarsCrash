import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { environment } from '@env/environment';
import { AuthService } from './auth.service';

const PUBLIC_AUTH = ['auth/login', 'auth/register', 'auth/verify-otp', 'auth/refresh', 'auth/logout', 'auth/password/'];

function toApiUrl(url: string): string {
  if (url.startsWith('/api/')) return environment.apiUrl + url.slice('/api/'.length);
  if (url.startsWith('api/')) return environment.apiUrl + url.slice('api/'.length);
  return url;
}

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);

  const url = toApiUrl(req.url);
  if (url !== req.url) req = req.clone({ url });

  // Only our API gets the token.
  if (!req.url.startsWith(environment.apiUrl)) return next(req);

  const path = req.url.slice(environment.apiUrl.length);
  if (PUBLIC_AUTH.some(p => path.startsWith(p))) return next(req);

  const token = auth.accessToken();
  const authedReq = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(authedReq).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status !== 401) return throwError(() => err);

      // Sent with a token that has since been replaced (another request refreshed): just retry with the new one.
      const current = auth.accessToken();
      if (current && current !== token) {
        return next(req.clone({ setHeaders: { Authorization: `Bearer ${current}` } }));
      }

      if (auth.refreshToken()) {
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