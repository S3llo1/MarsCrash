import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RegisterFacade } from './register.facade';

@Component({
  selector: 'app-register',
  providers: [RegisterFacade],
  imports: [RouterLink],
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss',
})
export class RegisterComponent {
  protected readonly facade = inject(RegisterFacade);
}