import { DatePipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy, Component, DestroyRef, HostListener, computed, effect, inject, signal, untracked,
} from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { DialogService } from '@core/ui/dialog.service';
import { AuthService } from '@core/auth/auth.service';
import { AdminApiService } from '@core/api/admin-api.service';
import { problemMessage } from '@core/api/problem-message';
import { PendingAttachment } from '@core/models/admin.models';
import { AdminStore, ago, humanise } from '../admin.store';

const REASONS = ['Blurry or unreadable', 'Wrong category', 'Not related to this crash', 'Duplicate', 'Personal info visible'];

@Component({
  selector: 'app-admin-review',
  standalone: true,
  imports: [RouterLink, DatePipe, DecimalPipe],
  templateUrl: './review.component.html',
  styleUrl: './review.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReviewComponent {
  readonly store = inject(AdminStore);
  readonly auth = inject(AuthService);
  private readonly api = inject(AdminApiService);
  private readonly dialog = inject(DialogService);
  private readonly sanitizer = inject(DomSanitizer);

  readonly reasons = REASONS;
  readonly humanise = humanise;
  readonly ago = ago;

  readonly search = signal('');
  readonly category = signal('all');
  readonly selectedId = signal<string | null>(null);
  readonly reason = signal<string | null>(null);
  readonly note = signal('');
  readonly busy = signal(false);

  // Preview of the selected file
  readonly previewUrl = signal<string | null>(null);
  readonly previewSafe = computed<SafeResourceUrl | null>(() => {
    const url = this.previewUrl();
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });
  readonly previewLoading = signal(false);
  readonly previewError = signal(false);

  readonly categories = computed(() => [...new Set(this.store.attachments().map(a => a.category))]);

  readonly items = computed(() => {
    const term = this.search().trim().toLowerCase();
    const cat = this.category();
    return this.store.attachments().filter(a =>
      (cat === 'all' || a.category === cat) &&
      (!term || a.marsId.toLowerCase().includes(term) || a.originalFileName.toLowerCase().includes(term)));
  });

  readonly selected = computed<PendingAttachment | null>(() => {
    const list = this.items();
    return list.find(a => a.id === this.selectedId()) ?? list[0] ?? null;
  });

  readonly isImage = computed(() => this.selected()?.contentType.startsWith('image/') ?? false);
  readonly isPdf = computed(() => this.selected()?.contentType === 'application/pdf');
  readonly rejectReason = computed(() => [this.reason(), this.note().trim()].filter(Boolean).join(' — '));

  constructor() {
    // Load the file whenever the selection changes; release the previous blob URL.
    effect(() => {
      const item = this.selected();
      untracked(() => void this.loadPreview(item));
    });
    inject(DestroyRef).onDestroy(() => this.revokePreview());
  }

  select(a: PendingAttachment): void {
    this.selectedId.set(a.id);
    this.reason.set(null);
    this.note.set('');
  }

  toggleReason(r: string): void {
    this.reason.update(cur => (cur === r ? null : r));
  }

  async verify(): Promise<void> {
    await this.review(true);
  }

  async reject(): Promise<void> {
    if (!this.rejectReason()) {
      await this.dialog.warning('Pick a reason', 'Choose why the upload is rejected, or type a note. The reporter sees it.');
      return;
    }
    await this.review(false);
  }

  private async review(approve: boolean): Promise<void> {
    const item = this.selected();
    if (!item || this.busy()) return;

    const list = this.items();
    const index = list.findIndex(a => a.id === item.id);
    const next = list[index + 1] ?? list[index - 1] ?? null;

    this.busy.set(true);
    try {
      await this.api.reviewAttachment(item.id, { approve, rejectionReason: approve ? null : this.rejectReason() });
      this.store.removeAttachment(item.id);
      this.selectedId.set(next?.id ?? null);
      this.reason.set(null);
      this.note.set('');
    } catch (err) {
      await this.dialog.error(approve ? 'Could not verify' : 'Could not reject', problemMessage(err));
    } finally {
      this.busy.set(false);
    }
  }

  openFull(): void {
    const url = this.previewUrl();
    if (url) window.open(url, '_blank', 'noopener');
  }

  // J / K move, V verifies, R rejects. Ignored while typing.
  @HostListener('window:keydown', ['$event'])
  onKey(e: KeyboardEvent): void {
    const target = e.target as HTMLElement | null;
    if (e.ctrlKey || e.metaKey || e.altKey || target?.closest('input, textarea, select, [contenteditable]')) return;

    const list = this.items();
    const index = list.findIndex(a => a.id === this.selected()?.id);
    switch (e.key.toLowerCase()) {
      case 'j': if (list[index + 1]) { this.select(list[index + 1]); e.preventDefault(); } break;
      case 'k': if (index > 0) { this.select(list[index - 1]); e.preventDefault(); } break;
      case 'v': void this.verify(); e.preventDefault(); break;
      case 'r': void this.reject(); e.preventDefault(); break;
    }
  }

  private async loadPreview(item: PendingAttachment | null): Promise<void> {
    this.revokePreview();
    this.previewError.set(false);
    if (!item) return;

    this.previewLoading.set(true);
    try {
      const blob = await this.api.attachmentFile(item.crashReportId, item.id);
      if (this.selected()?.id !== item.id) return; // selection moved on while loading
      this.previewUrl.set(URL.createObjectURL(blob));
    } catch {
      this.previewError.set(true);
    } finally {
      this.previewLoading.set(false);
    }
  }

  private revokePreview(): void {
    const url = this.previewUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewUrl.set(null);
  }

  value(e: Event): string {
    return (e.target as HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement).value;
  }
}
