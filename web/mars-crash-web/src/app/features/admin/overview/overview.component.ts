import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';
import { AdminStore, Period, ago, timeLeft } from '../admin.store';

@Component({
  selector: 'app-admin-overview',
  standalone: true,
  imports: [RouterLink, DatePipe],
  templateUrl: './overview.component.html',
  styleUrl: './overview.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OverviewComponent {
  readonly store = inject(AdminStore);
  readonly auth = inject(AuthService);
  readonly today = new Date();
  readonly ago = ago;
  readonly timeLeft = timeLeft;

  readonly periods: { value: Period; label: string }[] = [
    { value: 7, label: '7 days' },
    { value: 30, label: '30 days' },
    { value: 365, label: 'This year' },
  ];

  readonly nextDraft = computed(() => this.store.expiringDrafts()[0] ?? null);

  barHeight(count: number): number {
    return count === 0 ? 0 : Math.max(4, Math.round((count / this.store.barMax()) * 100));
  }
}
