import { Routes } from '@angular/router';
import { authGuard } from '@core/auth/auth.guard';
import { officialGuard } from '@core/auth/official.guard';
import { unsavedChangesGuard } from '@core/ui/unsaved-changes.guard';
import { AppLayoutComponent } from '@shared/layout/app-layout.component';

// Every screen loads on demand: the first visit downloads only the shell and the page it opens
// (usually the login page), not the report editor and admin area as well.
export const routes: Routes = [
  {
    path: 'login',
    title: 'Sign in · MARS',
    loadComponent: () => import('@features/auth/login/login.component').then(m => m.LoginComponent),
  },
  {
    path: 'register',
    title: 'Register · MARS',
    loadComponent: () => import('@features/auth/register/register.component').then(m => m.RegisterComponent),
  },
  {
    path: 'forgot-password',
    title: 'Reset password · MARS',
    loadComponent: () => import('@features/auth/forgot-password/forgot-password.component').then(m => m.ForgotPasswordComponent),
  },
  {
    path: '',
    component: AppLayoutComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'reports',
        title: 'Reports · MARS',
        loadComponent: () => import('@features/crash-reports/records/main-records.component').then(m => m.MainRecordsComponent),
      },
      {
        path: 'reports/:id',
        title: 'CR1 report · MARS',
        canDeactivate: [unsavedChangesGuard],
        loadComponent: () =>
          import('@features/crash-reports/report-editor/crash-report-container.component').then(m => m.CrashReportContainerComponent),
      },
      {
        path: 'admin',
        canActivate: [officialGuard],
        loadChildren: () => import('@features/admin/admin.routes').then(m => m.ADMIN_ROUTES),
      },
      { path: '', redirectTo: 'reports', pathMatch: 'full' },
    ],
  },
  { path: '**', redirectTo: 'reports' },
];
