import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { DialogHostComponent } from '@shared/components/dialog-host/dialog-host.component';
import { ToastHostComponent } from '@shared/components/toast-host/toast-host.component';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, DialogHostComponent, ToastHostComponent],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  protected readonly title = signal('mars-crash-web');
}
