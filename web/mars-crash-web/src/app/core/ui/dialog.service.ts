import { Injectable, signal } from '@angular/core';

export type DialogKind = 'success' | 'error' | 'warning' | 'danger' | 'info' | 'question';

export interface DialogOptions {
  title: string;
  text?: string;
  kind?: DialogKind;
  confirmText?: string;
  cancelText?: string;
  /** Show a Cancel button (confirmations). */
  showCancel?: boolean;
  /** Auto-close after SUCCESS_TIMER_MS (success popups). */
  autoClose?: boolean;
}

export interface ActiveDialog {
  id: number;
  title: string;
  text: string;
  kind: DialogKind;
  confirmText: string;
  cancelText: string;
  showCancel: boolean;
  autoClose: boolean;
}

interface QueuedDialog extends ActiveDialog {
  resolve: (confirmed: boolean) => void;
}

/** Keep in sync with $timer in dialog-host.component.scss. */
export const SUCCESS_TIMER_MS = 2200;

/**
 * Central confirmation & alert popups (rendered once by <app-dialog-host />).
 *
 *   if (await dialog.confirm({ title: 'Remove driver B?' })) { … }
 *   dialog.success('Section A saved');
 */
@Injectable({ providedIn: 'root' })
export class DialogService {
  private readonly queue: QueuedDialog[] = [];
  private active: QueuedDialog | null = null;
  private timer: ReturnType<typeof setTimeout> | null = null;
  private nextId = 1;

  /** The dialog on screen, or null. */
  readonly current = signal<ActiveDialog | null>(null);

  open(opts: DialogOptions): Promise<boolean> {
    return new Promise<boolean>(resolve => {
      const kind = opts.kind ?? 'info';
      this.queue.push({
        id: this.nextId++,
        title: opts.title,
        text: opts.text ?? '',
        kind,
        confirmText: opts.confirmText ?? 'OK',
        cancelText: opts.cancelText ?? 'Cancel',
        showCancel: opts.showCancel ?? false,
        autoClose: opts.autoClose ?? false,
        resolve,
      });
      if (!this.active) this.showNext();
    });
  }

  /** Yes / No question. Resolves true only when the user confirms. */
  confirm(opts: Omit<DialogOptions, 'showCancel'>): Promise<boolean> {
    return this.open({ kind: 'question', confirmText: 'Yes, continue', ...opts, showCancel: true });
  }

  /** Destructive confirmation (red button). */
  confirmDanger(opts: Omit<DialogOptions, 'showCancel' | 'kind'>): Promise<boolean> {
    return this.open({ confirmText: 'Remove', ...opts, kind: 'danger', showCancel: true });
  }

  /** Sweet-alert style success that closes itself. */
  success(title: string, text = ''): Promise<boolean> {
    return this.open({ title, text, kind: 'success', confirmText: 'Done', autoClose: true });
  }

  error(title: string, text = ''): Promise<boolean> {
    return this.open({ title, text, kind: 'error', confirmText: 'OK' });
  }

  warning(title: string, text = ''): Promise<boolean> {
    return this.open({ title, text, kind: 'warning', confirmText: 'OK' });
  }

  /** Called by the host: confirm button, Enter → true; cancel or Escape → false. Clicking the backdrop does nothing. */
  close(confirmed: boolean): void {
    if (!this.active) return;
    if (this.timer) clearTimeout(this.timer);
    this.timer = null;
    const done = this.active;
    this.active = null;
    this.current.set(null);
    // A success popup that times out or is dismissed still counts as acknowledged
    done.resolve(done.autoClose ? true : confirmed);
    // Let the leave animation finish before the next one appears
    setTimeout(() => this.showNext(), 120);
  }

  private showNext(): void {
    const next = this.queue.shift();
    if (!next) return;
    this.active = next;
    this.current.set({
      id: next.id,
      title: next.title,
      text: next.text,
      kind: next.kind,
      confirmText: next.confirmText,
      cancelText: next.cancelText,
      showCancel: next.showCancel,
      autoClose: next.autoClose,
    });
    if (next.autoClose) this.timer = setTimeout(() => this.close(true), SUCCESS_TIMER_MS);
  }
}