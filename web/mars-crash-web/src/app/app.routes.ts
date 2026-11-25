import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { officialGuard } from './core/auth/official.guard';
import { LoginComponent } from './features/auth/Login/login.component';
import { RegisterComponent } from './features/auth/register/register.component';
import { MainRecordsComponent } from './features/crash-reports/main-records.component';
import { CrashReportContainerComponent } from './features/crash-reports/container/crash-report-container.component';
import { AppLayoutComponent } from './shared/layout/app-layout.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  {
    path: '',
    component: AppLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: 'reports', component: MainRecordsComponent },
      { path: 'reports/:id', component: CrashReportContainerComponent },
      {
        path: 'admin',
        canActivate: [officialGuard],
        loadChildren: () => import('./features/admin/admin.routes').then(m => m.ADMIN_ROUTES),
      },
      { path: '', redirectTo: 'reports', pathMatch: 'full' },
    ],
  },
  { path: '**', redirectTo: 'reports' },
];