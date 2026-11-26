import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DialogService } from '@core/ui/dialog.service';
import { AdminApiService } from '@core/api/admin-api.service';
import { problemMessage } from '@core/api/problem-message';
import { StationTransfer } from '@core/models/admin.models';
import { AdminStore, ago } from '../admin.store';

@Component({
  selector: 'app-admin-transfers',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './transfers.component.html',
  styleUrl: './transfers.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TransfersComponent {
  readonly store = inject(AdminStore);
  private readonly api = inject(AdminApiService);
  private readonly dialog = inject(DialogService);

  readonly busyId = signal<string | null>(null);
  readonly ago = ago;

  async accept(t: StationTransfer): Promise<void> {
    const ok = await this.dialog.confirm({
      title: 'Accept this transfer?',
      text: 'The report moves to your station and your officers take it over.',
      kind: 'question',
      confirmText: 'Accept',
    });
    if (!ok) return;

    this.busyId.set(t.id);
    try {
      await this.api.acceptTransfer(t.id);
      this.store.removeTransfer(t.id);
      void this.dialog.success('Transfer accepted');
    } catch (err) {
      await this.dialog.error('Could not accept', problemMessage(err));
    } finally {
      this.busyId.set(null);
    }
  }

  short(id: string): string {
    return id.slice(0, 8);
  }
}
