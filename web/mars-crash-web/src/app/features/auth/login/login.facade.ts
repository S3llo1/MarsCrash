import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';
import { LoginChallenge } from '@core/models/mars-crash.models';

export type IdentifierKind = 'empty' | 'id' | 'email' | 'unknown';
export type LoginStage = 'credentials' | 'otp';

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;
const OTP_LENGTH = 6;

/**
 * Two-step sign-in. Step 1: ID number / email and password. When they are right the API sends a one-time PIN
 * and the screen switches to step 2, where the PIN completes the sign-in. No session exists before step 2.
 */
@Injectable()
export class LoginFacade {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  /** Where to go after signing in (the page the officer was on), always inside this app. */
  private readonly returnUrl = AuthService.safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
  /** Shown above the form when the session ran out, so the officer knows why they are here. */
  readonly sessionExpired = this.route.snapshot.queryParamMap.has('expired');

  // ── Step 1: credentials ──
  readonly identifier = signal('');
  readonly password = signal('');
  readonly showPassword = signal(false);
  readonly capsLock = signal(false);

  // ── Step 2: one-time PIN ──
  readonly stage = signal<LoginStage>('credentials');
  readonly challenge = signal<LoginChallenge | null>(null);
  readonly otp = signal('');
  readonly resendIn = signal(0);
  readonly resending = signal(false);
  readonly info = signal<string | null>(null);

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  private timer: ReturnType<typeof setInterval> | null = null;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.stopTimer());
  }

  readonly identifierKind = computed<IdentifierKind>(() => {
    const v = this.identifier().trim();
    if (!v) return 'empty';
    if (/^\d+$/.test(v)) return 'id';
    if (v.includes('@')) return 'email';
    return 'unknown';
  });

  /** Valid = 13 digits with a passing Luhn checksum (SA ID standard). */
  readonly identifierValid = computed(() => {
    const v = this.identifier().trim();
    switch (this.identifierKind()) {
      case 'id': return v.length === 13 && this.luhn(v);
      case 'email': return EMAIL_RE.test(v);
      default: return false;
    }
  });

  readonly identifierHint = computed(() => {
    const v = this.identifier().trim();
    switch (this.identifierKind()) {
      case 'id':
        if (v.length < 13) return `SA ID · ${v.length}/13 digits`;
        if (v.length > 13) return 'SA ID numbers have 13 digits';
        return this.identifierValid() ? 'Valid SA ID number' : 'ID number checksum does not match';
      case 'email':
        return this.identifierValid() ? 'Email address' : 'Enter a complete email address';
      case 'unknown':
        return 'Use your 13-digit ID number or email';
      default:
        return null;
    }
  });

  readonly canSubmit = computed(() => !!this.identifier().trim() && !!this.password() && !this.loading());
  readonly canVerify = computed(() => this.otp().length === OTP_LENGTH && !this.loading());
  readonly otpDigits = computed(() => Array.from({ length: OTP_LENGTH }, (_, i) => this.otp()[i] ?? ''));
  readonly otherChannel = computed<'Email' | 'Sms' | null>(() => {
    const c = this.challenge();
    if (!c) return null;
    if (c.channel === 'Email') return c.canUseSms ? 'Sms' : null;
    return 'Email';
  });

  setIdentifier(value: string): void {
    this.identifier.set(value);
    this.error.set(null);
  }

  setPassword(value: string): void {
    this.password.set(value);
    this.error.set(null);
  }

  onPasswordKey(event: KeyboardEvent): void {
    this.capsLock.set(event.getModifierState?.('CapsLock') ?? false);
  }

  togglePassword(): void {
    this.showPassword.update(v => !v);
  }

  /** Digits only, at most six; submits by itself when the sixth digit arrives (typed, pasted or autofilled). */
  setOtp(value: string): void {
    const digits = value.replace(/\D/g, '').slice(0, OTP_LENGTH);
    this.otp.set(digits);
    this.error.set(null);
    if (digits.length === OTP_LENGTH && !this.loading()) void this.verify();
  }

  // ── Step 1 ──
  async submit(): Promise<void> {
    if (this.loading()) return;
    if (!this.identifier().trim() || !this.password()) {
      this.error.set('Enter your ID number or email, and your password.');
      return;
    }

    this.loading.set(true);
    this.error.set(null);
    try {
      const challenge = await this.auth.login(this.identifier().trim(), this.password());
      this.enterOtpStage(challenge);
    } catch (err: any) {
      if (err?.status === 403 && err?.error?.code === 'AccountPendingActivation') {
        await this.router.navigate(['/register'], { queryParams: { verify: this.identifier().trim() } });
        return;
      }
      this.error.set(this.credentialsError(err));
    } finally {
      this.loading.set(false);
    }
  }

  // ── Step 2 ──
  async verify(): Promise<void> {
    const challenge = this.challenge();
    if (!challenge || this.loading() || this.otp().length !== OTP_LENGTH) return;

    this.loading.set(true);
    this.error.set(null);
    try {
      await this.auth.verifyLogin(challenge.challengeId, this.otp());
      this.stopTimer();
      this.password.set('');
      await this.router.navigateByUrl(this.returnUrl);
    } catch (err: any) {
      const code = err?.error?.code as string | undefined;
      this.otp.set('');
      if (code === 'ChallengeInvalid' || code === 'ChallengeExpired') {
        this.backToCredentials('Your sign-in timed out. Enter your password again.');
        return;
      }
      this.error.set(err?.error?.detail ?? this.connectionError(err) ?? 'That PIN did not work. Try again.');
    } finally {
      this.loading.set(false);
    }
  }

  async resend(channel: 'Email' | 'Sms' | null = null): Promise<void> {
    const challenge = this.challenge();
    if (!challenge || this.resending() || (this.resendIn() > 0 && !channel)) return;

    this.resending.set(true);
    this.error.set(null);
    try {
      const next = await this.auth.resendLoginOtp(challenge.challengeId, channel);
      this.enterOtpStage(next);
      this.info.set(`A new PIN was sent to ${next.destination}.`);
    } catch (err: any) {
      const code = err?.error?.code as string | undefined;
      if (code === 'ChallengeExpired' || code === 'ChallengeInvalid') {
        this.backToCredentials('Your sign-in timed out. Enter your password again.');
        return;
      }
      this.error.set(err?.error?.detail ?? this.connectionError(err) ?? 'Could not send a new PIN.');
    } finally {
      this.resending.set(false);
    }
  }

  /** "Use a different account": back to step 1 with the ID kept and the password cleared. */
  backToCredentials(message: string | null = null): void {
    this.stopTimer();
    this.stage.set('credentials');
    this.challenge.set(null);
    this.otp.set('');
    this.password.set('');
    this.info.set(null);
    this.error.set(message);
  }

  private enterOtpStage(challenge: LoginChallenge): void {
    this.challenge.set(challenge);
    this.otp.set('');
    this.info.set(null);
    this.stage.set('otp');
    this.startTimer(challenge.resendAfterSeconds);
  }

  private startTimer(seconds: number): void {
    this.stopTimer();
    this.resendIn.set(seconds);
    this.timer = setInterval(() => {
      const left = this.resendIn() - 1;
      this.resendIn.set(Math.max(0, left));
      if (left <= 0) this.stopTimer();
    }, 1000);
  }

  private stopTimer(): void {
    if (this.timer) clearInterval(this.timer);
    this.timer = null;
  }

  private credentialsError(err: any): string {
    return this.connectionError(err) ?? (err?.status === 423
      ? 'Too many failed attempts. Your account is locked for a few minutes.'
      : err?.status === 400 && err?.error?.errors
        ? Object.values(err.error.errors as Record<string, string[]>).flat().join(' ')
        : 'Incorrect ID number, email or password.');
  }

  private connectionError(err: any): string | null {
    if (err?.status === 0) return 'Can’t reach the server. Check your connection and try again.';
    if (err?.status === 429) return err?.error?.detail ?? 'Too many attempts. Wait a few minutes before trying again.';
    return null;
  }

  private luhn(digits: string): boolean {
    let sum = 0;
    for (let i = 0; i < digits.length; i++) {
      let d = +digits[digits.length - 1 - i];
      if (i % 2 === 1) {
        d *= 2;
        if (d > 9) d -= 9;
      }
      sum += d;
    }
    return sum % 10 === 0;
  }
}
