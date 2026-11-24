import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthUser, AuthTokenResponse } from '../models/mars-crash.models';

const TOKEN_KEY = 'mc_access_token';
const REFRESH_KEY = 'mc_refresh_token';
const USER_KEY = 'mc_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  readonly accessToken = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  readonly refreshToken = signal<string | null>(localStorage.getItem(REFRESH_KEY));
  readonly user = signal<AuthUser | null>(this.readUser());

  readonly isAuthenticated = computed(() => !!this.accessToken());
  readonly isOfficerOrAdmin = computed(() => {
    const roles = this.user()?.roles ?? [];
    return roles.some(r => r === 'Officer' || r === 'DistrictAdmin' || r === 'NationalAdmin');
  });

  async register(payload: {
    idNumber: string; cellNumber: string; email: string; password: string | null;
    firstName: string; lastName: string; initials: string; preferredChannel: 'Email' | 'Sms';
  }): Promise<{ message: string }> {
    return firstValueFrom(this.http.post<{ message: string }>('/api/auth/register', payload));
  }

  async verifyOtp(identifier: string, otpCode: string, newPassword: string | null): Promise<void> {
    const res = await firstValueFrom(
      this.http.post<AuthTokenResponse>('/api/auth/verify-otp', { identifier, otpCode, newPassword })
    );
    this.storeSession(res);
  }

  async login(identifier: string, password: string): Promise<void> {
    const res = await firstValueFrom(
      this.http.post<AuthTokenResponse>('/api/auth/login', { identifier, password })
    );
    this.storeSession(res);
  }

  async tryRefresh(): Promise<string | null> {
    const rt = this.refreshToken();
    if (!rt) return null;
    try {
      const res = await firstValueFrom(
        this.http.post<AuthTokenResponse>('/api/auth/refresh', { refreshToken: rt })
      );
      this.storeSession(res);
      return res.accessToken;
    } catch {
      this.logout();
      return null;
    }
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(USER_KEY);
    this.accessToken.set(null);
    this.refreshToken.set(null);
    this.user.set(null);
    void this.router.navigate(['/login']);
  }

  private storeSession(res: AuthTokenResponse): void {
    localStorage.setItem(TOKEN_KEY, res.accessToken);
    localStorage.setItem(REFRESH_KEY, res.refreshToken);
    localStorage.setItem(USER_KEY, JSON.stringify(res.user));
    this.accessToken.set(res.accessToken);
    this.refreshToken.set(res.refreshToken);
    this.user.set(res.user);
  }

  private readUser(): AuthUser | null {
    try {
      const raw = localStorage.getItem(USER_KEY);
      return raw ? (JSON.parse(raw) as AuthUser) : null;
    } catch {
      return null;
    }
  }
}