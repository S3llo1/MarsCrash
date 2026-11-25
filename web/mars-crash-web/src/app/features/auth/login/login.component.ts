import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LoginFacade } from './login.facade';

@Component({
  selector: 'app-login',
  providers: [LoginFacade],
  imports: [RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  protected readonly facade = inject(LoginFacade);
}