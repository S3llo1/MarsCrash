import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';
import { AdminShellComponent } from './shell/admin-shell.component';

/** Users & access is for district and national admins; officers go back to the command centre. */
const adminOnly: CanActivateFn = () =>
  inject(AuthService).isAdmin() ? true : inject(Router).createUrlTree(['/admin']);

/**
 * app.routes.ts:
 *   { path: 'admin', canActivate: [authGuard, officialGuard],
 *     loadChildren: () => import('./features/admin/admin.routes').then(m => m.ADMIN_ROUTES) },
 */
export const ADMIN_ROUTES: Routes = [
  {
    path: '',
    component: AdminShellComponent,
    children: [
      {
        path: '',
        title: 'Command centre · MARS',
        loadComponent: () => import('./overview/overview.component').then(m => m.OverviewComponent),
      },
      {
        path: 'review',
        title: 'Review reports · MARS',
        canActivate: [adminOnly],
        loadComponent: () => import('./review-reports/review-reports.component').then(m => m.ReviewReportsComponent),
      },
      {
        path: 'review/uploads',
        title: 'Review uploads · MARS',
        loadComponent: () => import('./review/review.component').then(m => m.ReviewComponent),
      },
      {
        path: 'transfers',
        title: 'Station transfers · MARS',
        loadComponent: () => import('./transfers/transfers.component').then(m => m.TransfersComponent),
      },
      {
        path: 'users',
        title: 'Users & access · MARS',
        canActivate: [adminOnly],
        loadComponent: () => import('./users/users.component').then(m => m.UsersComponent),
      },
      {
        path: 'stations',
        title: 'Stations · MARS',
        canActivate: [adminOnly],
        loadComponent: () => import('./stations/stations.component').then(m => m.StationsComponent),
      },
    ],
  },
];
