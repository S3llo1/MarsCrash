import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { LoginComponent } from './features/auth/Login/login.component';
import { RegisterComponent } from './features/auth/register/register.component';
import { MainRecordsComponent } from './features/crash-reports/main-records.component';
import { CrashReportContainerComponent } from './features/crash-reports/container/crash-report-container.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'reports', component: MainRecordsComponent, canActivate: [authGuard] },
  { path: 'reports/:id', component: CrashReportContainerComponent, canActivate: [authGuard] },
  { path: '', redirectTo: 'reports', pathMatch: 'full' },
  { path: '**', redirectTo: 'reports' },
];