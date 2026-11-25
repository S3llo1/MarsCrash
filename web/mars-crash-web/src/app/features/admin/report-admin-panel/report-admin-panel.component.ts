import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { DialogService } from '@core/ui/dialog.service';
import { AuditLogEntry } from '@core/models/admin.models';
import { AdminApiService } from '@core/api/admin-api.service';
import { problemMessage } from '@core/api/problem-message';


export interface PanelPerson {
  id: string;
  surname?: string | null;
  initials?: string | null;
  role?: string | null;
  injurySeverityCode?: string | null;
}

const FATAL = '1';

/**
 * Officer/admin actions for one report: extend the draft, Rule 29 fatal update, audit trail.
 * Drop on the report page:  <app-report-admin-panel [reportId]="r.id" [status]="r.status" [persons]="r.persons" (changed)="store.reload()" />
 */
@Component({
  selector: 'app-report-admin-panel',
  standalone: true,
  imports: [DatePipe],
  templateUrl: './report-admin-panel.component.html',
  styleUrl: './report-admin-panel.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReportAdminPanelComponent {
  private readonly api = inject(AdminApiService);
  private readonly dialog = inject(DialogService);

  readonly reportId = input.required<string>();
  readonly status = input.required<string>();
  readonly persons = input<PanelPerson[]>([]);
  readonly changed = output<void>();

  readonly busy = signal(false);
  readonly canExtend = computed(() => !['Submitted', 'Cancelled'].includes(this.status()));
  readonly living = computed(() => this.persons().filter(p => p.injurySeverityCode !== FATAL));

  // Extend popup
  readonly extendOpen = signal(false);
  readonly extendHours = signal(48);

  // Rule 29 popup
  readonly fatalPerson = signal<PanelPerson | null>(null);
  readonly fatalReason = signal('');

  // Audit trail
  readonly auditOpen = signal(false);
  readonly auditLogs = signal<AuditLogEntry[] | null>(null);

  readonly hourOptions = [24, 48, 72, 168];

  label(p: PanelPerson): string {
    return [p.initials, p.surname].filter(Boolean).join(' ') || 'Unnamed';
  }

  value(event: Event): string {
    return (event.target as HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement).value;
  }

  // ───────────── Extend ─────────────
  async confirmExtend(): Promise<void> {
    await this.run(async () => {
      const res = await this.api.extendDraft(this.reportId(), { extraHours: this.extendHours() });
      this.extendOpen.set(false);
      void this.dialog.success('Draft extended', res.expiresAtUtc ? `Now expires ${new Date(res.expiresAtUtc).toLocaleString('en-ZA')}` : '');
    }, 'Could not extend');
  }

  // ───────────── Rule 29 ─────────────
  openFatal(p: PanelPerson): void {
    this.fatalReason.set('');
    this.fatalPerson.set(p);
  }

  async confirmFatal(): Promise<void> {
    const person = this.fatalPerson();
    const reason = this.fatalReason().trim();
    if (!person || !reason) return;

    await this.run(async () => {
      await this.api.markFatal(this.reportId(), person.id, { reason });
      this.fatalPerson.set(null);
      void this.dialog.success('Marked as fatal', `${this.label(person)} — Rule 29 update recorded.`);
    }, 'Rule 29 update failed');
  }

  // ───────────── Audit ─────────────
  async toggleAudit(): Promise<void> {
    const open = !this.auditOpen();
    this.auditOpen.set(open);
    if (!open || this.auditLogs()) return;
    try {
      this.auditLogs.set(await this.api.auditLogs(this.reportId()));
    } catch (err) {
      this.auditOpen.set(false);
      await this.dialog.error('Could not load audit trail', problemMessage(err));
    }
  }

  private async run(action: () => Promise<void>, errorTitle: string): Promise<void> {
    this.busy.set(true);
    try {
      await action();
      this.auditLogs.set(null); // new entry on the server
      this.changed.emit();
    } catch (err) {
      await this.dialog.error(errorTitle, problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }
}
