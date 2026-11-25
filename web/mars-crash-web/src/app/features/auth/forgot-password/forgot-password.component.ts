import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ForgotPasswordFacade } from './forgot-password.facade';

/** Reset a forgotten password with a PIN sent by email. Shares the login page's look. */
@Component({
  selector: 'app-forgot-password',
  providers: [ForgotPasswordFacade],
  imports: [RouterLink],
  templateUrl: './forgot-password.component.html',
  styleUrls: ['../login/login.component.scss', './forgot-password.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForgotPasswordComponent {
  protected readonly facade = inject(ForgotPasswordFacade);

  protected value(e: Event): string {
    return (e.target as HTMLInputElement).value;
  }
}
