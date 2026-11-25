import { Injectable, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { problemMessage } from '@core/api/problem-message';
import { AuthService } from '@core/auth/auth.service';

@Injectable()
export class RegisterFacade {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly idNumber = signal('');
  readonly cellNumber = signal('');
  readonly email = signal('');
  readonly password = signal('');
  readonly firstName = signal('');
  readonly lastName = signal('');
  readonly initials = signal('');
  readonly channel = signal<'Email' | 'Sms'>('Email');

  readonly otpStage = signal(false);
  readonly otpCode = signal('');
  readonly newPassword = signal('');
  readonly infoMessage = signal('Check your API terminal (Dev) or Email/SMS for the 6-digit OTP.');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  constructor() {
    const pendingId = this.route.snapshot.queryParamMap.get('verify');
    if (pendingId) {
      this.idNumber.set(pendingId);
      this.otpStage.set(true);
    }
  }

  async register(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const res = await this.auth.register({
        idNumber: this.idNumber(),
        cellNumber: this.cellNumber(),
        email: this.email(),
        password: this.password() || null,
        firstName: this.firstName(),
        lastName: this.lastName(),
        initials: this.initials(),
        preferredChannel: this.channel(),
      });
      this.infoMessage.set(res.message);
      this.otpStage.set(true);
    } catch (err: any) {
      this.error.set(problemMessage(err, 'Registration failed. Check required fields.'));
    } finally {
      this.loading.set(false);
    }
  }

  async verifyOtp(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const identifier = this.idNumber() || this.email();
      await this.auth.verifyOtp(identifier, this.otpCode(), this.password() ? null : this.newPassword());
      await this.router.navigate(['/reports']);
    } catch (err: any) {
      this.error.set(problemMessage(err, 'OTP verification failed.'));
    } finally {
      this.loading.set(false);
    }
  }
}