import { Injectable, signal } from '@angular/core';

export type ToastKind = 'success' | 'info' | 'error';

export interface Toast {
  id: number;
  kind: ToastKind;
  text: string;
}

/**
 * Short notices that fade on their own (e.g. "Section B saved"), for routine confirmations that should not
 * stop the officer. Anything that needs a decision or must not be missed stays a dialog (DialogService).
 */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private nextId = 1;
  readonly toasts = signal<Toast[]>([]);

  success(text: string): void { this.show('success', text); }
  info(text: string): void { this.show('info', text); }
  error(text: string): void { this.show('error', text, 6000); }

  dismiss(id: number): void {
    this.toasts.update(list => list.filter(t => t.id !== id));
  }

  private show(kind: ToastKind, text: string, ms = 3000): void {
    const id = this.nextId++;
    // At most three on screen; the oldest goes first.
    this.toasts.update(list => [...list.slice(-2), { id, kind, text }]);
    setTimeout(() => this.dismiss(id), ms);
  }
}
