import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AppHeaderComponent } from '../components/app-header/app-header.component';
import { AppFooterComponent } from '../components/app-footer/app-footer.component';


@Component({
  selector: 'app-layout',
  standalone: true,
  imports: [RouterOutlet, AppHeaderComponent, AppFooterComponent],
  template: `
    <app-header class="layout__head" />
    <div class="layout__page"><router-outlet /></div>
    <app-footer />
  `,
  styles: [`
    :host { min-height: 100vh; display: flex; flex-direction: column; background: color-mix(in srgb, #f3efe4 38%, #fff); }
    .layout__head { position: sticky; top: 0; z-index: 30; }
    .layout__page { flex: 1 0 auto; }
  `],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppLayoutComponent {}
