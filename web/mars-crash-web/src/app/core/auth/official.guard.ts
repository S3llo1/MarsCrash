import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const officialGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isOfficerOrAdmin() ? true : inject(Router).createUrlTree(['/reports']);
};