import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { setFaroUser } from '@core/observability/faro';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { environment } from '@env/environment';
import { AuthUser, AuthTokenResponse, LoginChallenge } from '../models/mars-crash.models';

export interface PasswordResetChallenge {
  challengeId: string;
  message: string;
  expiresAtUtc: string;
  resendAfterSeconds: number;
}

const TOKEN_KEY = 'mc_access_token';
const REFRESH_KEY = 'mc_refresh_token';
const USER_KEY = 'mc_user';

const OFFICIAL_ROLES = ['Officer', 'DistrictAdmin', 'NationalAdmin'];
const ADMIN_ROLES = ['DistrictAdmin', 'NationalAdmin'];

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly api = `${environment.apiUrl}auth`;

  readonly accessToken = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  readonly refreshToken = signal<string | null>(localStorage.getItem(REFRESH_KEY));
  readonly user = signal<AuthUser | null>(this.readUser());

  readonly roles = computed(() => this.user()?.roles ?? []);
  readonly isAuthenticated = computed(() => !!this.accessToken());
  readonly isOfficerOrAdmin = computed(() => this.roles().some(r => OFFICIAL_ROLES.includes(r)));
  readonly isAdmin = computed(() => this.roles().some(r => ADMIN_ROLES.includes(r)));
  readonly isNationalAdmin = computed(() => this.roles().includes('NationalAdmin'));

  async register(payload: {
    idNumber: string; cellNumber: string; email: string; password: string | null;
    firstName: string; lastName: string; initials: string; preferredChannel: 'Email' | 'Sms';
  }): Promise<{ message: string }> {
    return firstValueFrom(this.http.post<{ message: string }>(`${this.api}/register`, payload));
  }

  async verifyOtp(identifier: string, otpCode: string, newPassword: string | null): Promise<void> {
    const res = await firstValueFrom(
      this.http.post<AuthTokenResponse>(`${this.api}/verify-otp`, { identifier, otpCode, newPassword })
    );
    this.storeSession(res);
  }

  /** Step 1: checks the password and sends a one-time PIN. No session yet. */
  login(identifier: string, password: string, channel: 'Email' | 'Sms' | null = null): Promise<LoginChallenge> {
    return firstValueFrom(this.http.post<LoginChallenge>(`${this.api}/login`, { identifier, password, channel }));
  }

  /** Step 2: the one-time PIN for the challenge; starts the session. */
  async verifyLogin(challengeId: string, otpCode: string): Promise<void> {
    const res = await firstValueFrom(
      this.http.post<AuthTokenResponse>(`${this.api}/login/verify`, { challengeId, otpCode })
    );
    this.storeSession(res);
  }

  /** New PIN for an open challenge (optionally to the other channel); the old PIN stops working. */
  resendLoginOtp(challengeId: string, channel: 'Email' | 'Sms' | null = null): Promise<LoginChallenge> {
    return firstValueFrom(this.http.post<LoginChallenge>(`${this.api}/login/resend`, { challengeId, channel }));
  }

  /** Password reset, step 1: the answer is the same whether or not the account exists. */
  forgotPassword(identifier: string): Promise<PasswordResetChallenge> {
    return firstValueFrom(this.http.post<PasswordResetChallenge>(`${this.api}/password/forgot`, { identifier }));
  }

  /** Password reset, step 2. The server signs out every device; the officer signs in again. */
  resetPassword(challengeId: string, otpCode: string, newPassword: string): Promise<{ message: string }> {
    return firstValueFrom(this.http.post<{ message: string }>(`${this.api}/password/reset`, { challengeId, otpCode, newPassword }));
  }

  /** The refresh in flight, shared by every request that hit 401 meanwhile. */
  private refreshing: Promise<string | null> | null = null;

  constructor() {
    // Browser monitoring knows which user (id only) an error happened for.
    effect(() => setFaroUser(this.user()?.id ?? null));

    // Another tab refreshed or signed out: follow it, so this tab never sends a refresh token that was already used.
    window.addEventListener('storage', e => {
      if (e.key !== TOKEN_KEY && e.key !== REFRESH_KEY && e.key !== null) return;
      const token = localStorage.getItem(TOKEN_KEY);
      if (!token && this.accessToken()) {
        this.clearSession();
        void this.router.navigate(['/login']);
        return;
      }
      this.accessToken.set(token);
      this.refreshToken.set(localStorage.getItem(REFRESH_KEY));
      this.user.set(this.readUser());
    });
  }

  /**
   * New access token from the refresh token. The server replaces the refresh token on every use, so concurrent
   * callers must share one request: a second request with the old token would fail and sign the officer out.
   */
  tryRefresh(): Promise<string | null> {
    this.refreshing ??= this.refreshOnce().finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  private async refreshOnce(): Promise<string | null> {
    // A different tab may already have refreshed: use its token rather than spend the old one.
    const stored = localStorage.getItem(REFRESH_KEY);
    if (stored && stored !== this.refreshToken()) {
      this.accessToken.set(localStorage.getItem(TOKEN_KEY));
      this.refreshToken.set(stored);
      this.user.set(this.readUser());
      return this.accessToken();
    }

    const rt = this.refreshToken();
    if (!rt) return null;
    try {
      const res = await firstValueFrom(
        this.http.post<AuthTokenResponse>(`${this.api}/refresh`, { refreshToken: rt })
      );
      this.storeSession(res);
      return res.accessToken;
    } catch {
      void this.logout({ expired: true });
      return null;
    }
  }

  /**
   * Signs out here and on the server (the refresh token stops working). expired = the session ran out:
   * the login page brings the officer back to where they were.
   */
  async logout(options: { expired?: boolean } = {}): Promise<void> {
    if (options.expired) {
      // The session is already gone: clear it and offer to come back to this page after signing in.
      const here = this.router.url;
      const returnUrl = here && !here.startsWith('/login') ? here : null;
      this.clearSession();
      await this.router.navigate(['/login'], returnUrl ? { queryParams: { returnUrl, expired: 1 } } : {});
      return;
    }

    // Signing out on purpose: leave the page first, so a screen with unsaved changes can still say "Stay".
    if (!(await this.router.navigate(['/login']))) return;
    const rt = this.refreshToken();
    if (rt) {
      // Best effort: never keep the officer waiting on the network to sign out.
      this.http.post(`${this.api}/logout`, { refreshToken: rt }).subscribe({ error: () => undefined });
    }
    this.clearSession();
  }

  /**
   * The access token, refreshed first when it expires within 30 s. For callers outside HttpClient (SignalR
   * reconnects), which the interceptor cannot retry.
   */
  async freshAccessToken(): Promise<string | null> {
    const token = this.accessToken();
    if (!token) return null;
    const exp = AuthService.expiresAtMs(token);
    return exp !== null && exp - Date.now() < 30_000 ? this.tryRefresh() : token;
  }

  private static expiresAtMs(jwt: string): number | null {
    try {
      const payload = JSON.parse(atob(jwt.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
      return typeof payload.exp === 'number' ? payload.exp * 1000 : null;
    } catch {
      return null;
    }
  }

  /** Only paths inside this app (never another site), and never back to the auth pages. */
  static safeReturnUrl(value: string | null | undefined): string {
    // "//host" and "/\host" are read by browsers as another site.
    if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) return '/reports';
    if (value.startsWith('/login') || value.startsWith('/register')) return '/reports';
    return value;
  }

  private clearSession(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(USER_KEY);
    this.accessToken.set(null);
    this.refreshToken.set(null);
    this.user.set(null);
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