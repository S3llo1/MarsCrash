import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';

export type IdentifierKind = 'empty' | 'id' | 'email' | 'unknown';

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;

@Injectable()
export class LoginFacade {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly identifier = signal('');
  readonly password = signal('');
  readonly showPassword = signal(false);
  readonly capsLock = signal(false);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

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

  async submit(): Promise<void> {
    if (this.loading()) return;
    if (!this.identifier().trim() || !this.password()) {
      this.error.set('Enter your ID number or email, and your password.');
      return;
    }

    this.loading.set(true);
    this.error.set(null);
    try {
      await this.auth.login(this.identifier().trim(), this.password());
      await this.router.navigate(['/reports']);
    } catch (err: any) {
      if (err?.status === 403 && err?.error?.code === 'AccountPendingActivation') {
        await this.router.navigate(['/register'], { queryParams: { verify: this.identifier().trim() } });
        return;
      }
      this.error.set(this.mapError(err));
    } finally {
      this.loading.set(false);
    }
  }

  private mapError(err: any): string {
    switch (err?.status) {
      case 0: return 'Can’t reach the server. Check your connection and try again.';
      case 429: return 'Too many attempts. Wait a few minutes before trying again.';
      default: return 'Incorrect ID number, email or password.';
    }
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