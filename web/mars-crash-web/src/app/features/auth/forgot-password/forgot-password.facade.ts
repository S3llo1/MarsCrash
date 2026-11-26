import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';
import { problemMessage } from '@core/api/problem-message';
import { ToastService } from '@core/ui/toast.service';

type Stage = 'request' | 'reset';

/**
 * Forgot password: 1) ID number or email → a PIN by email (the page never says whether the account exists);
 * 2) PIN + new password → signed out everywhere, back to the login page.
 */
@Injectable()
export class ForgotPasswordFacade {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  readonly stage = signal<Stage>('request');
  readonly identifier = signal('');
  readonly challengeId = signal<string | null>(null);
  readonly sentMessage = signal('');
  readonly otp = signal('');
  readonly password = signal('');
  readonly confirm = signal('');
  readonly showPassword = signal(false);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly resendIn = signal(0);

  private timer: ReturnType<typeof setInterval> | null = null;

  /** Same rules as the server: 8+ characters with a capital letter and a digit. */
  readonly longEnough = computed(() => this.password().length >= 8);
  readonly hasCapital = computed(() => /[A-Z]/.test(this.password()));
  readonly hasDigit = computed(() => /[0-9]/.test(this.password()));
  readonly mismatch = computed(() => !!this.confirm() && this.confirm() !== this.password());
  readonly canRequest = computed(() => !!this.identifier().trim() && !this.loading());
  readonly canReset = computed(() =>
    /^\d{6}$/.test(this.otp()) && this.longEnough() && this.hasCapital() && this.hasDigit()
    && this.confirm() === this.password() && !this.loading());

  constructor() {
    inject(DestroyRef).onDestroy(() => this.stopTimer());
  }

  async request(): Promise<void> {
    if (!this.canRequest()) return;
    this.loading.set(true);
    this.error.set(null);
    try {
      const res = await this.auth.forgotPassword(this.identifier().trim());
      this.challengeId.set(res.challengeId);
      this.sentMessage.set(res.message);
      this.stage.set('reset');
      this.startTimer(res.resendAfterSeconds);
    } catch (err) {
      this.error.set(problemMessage(err, 'Could not send the PIN. Try again.'));
    } finally {
      this.loading.set(false);
    }
  }

  async resend(): Promise<void> {
    if (this.resendIn() > 0) return;
    this.otp.set('');
    await this.request();
  }

  async reset(): Promise<void> {
    const id = this.challengeId();
    if (!id || !this.canReset()) return;
    this.loading.set(true);
    this.error.set(null);
    try {
      await this.auth.resetPassword(id, this.otp(), this.password());
      this.toast.success('Password changed. Sign in with your new password.');
      await this.router.navigate(['/login']);
    } catch (err) {
      this.otp.set('');
      this.error.set(problemMessage(err, 'The password could not be changed.'));
    } finally {
      this.loading.set(false);
    }
  }

  back(): void {
    this.stage.set('request');
    this.otp.set('');
    this.error.set(null);
    this.stopTimer();
  }

  setOtp(value: string): void {
    this.otp.set(value.replace(/\D/g, '').slice(0, 6));
  }

  private startTimer(seconds: number): void {
    this.stopTimer();
    this.resendIn.set(seconds);
    this.timer = setInterval(() => {
      this.resendIn.update(s => Math.max(0, s - 1));
      if (this.resendIn() === 0) this.stopTimer();
    }, 1000);
  }

  private stopTimer(): void {
    if (this.timer) clearInterval(this.timer);
    this.timer = null;
  }
}
