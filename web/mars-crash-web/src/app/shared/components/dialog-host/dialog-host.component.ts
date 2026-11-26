import { ChangeDetectionStrategy, Component, ElementRef, effect, inject, untracked, viewChild } from '@angular/core';
import { DialogService } from '@core/ui/dialog.service';

/** Renders DialogService popups. Place once, e.g. in app.component.html. */
@Component({
  selector: 'app-dialog-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:keydown.escape)': 'onEscape()',
    '(document:keydown.tab)': 'onTab($event)',
    '(document:keydown.shift.tab)': 'onTab($event)',
  },
  template: `
    @if (dialog.current(); as d) {
      <div class="overlay">
        <div class="backdrop"></div>

        <section
          #panel
          class="panel"
          [attr.data-kind]="d.kind"
          role="alertdialog"
          aria-modal="true"
          [attr.aria-labelledby]="'dlg-title-' + d.id"
          [attr.aria-describedby]="d.text ? 'dlg-text-' + d.id : null">

          <div class="icon" aria-hidden="true">
            @switch (d.kind) {
              @case ('success') {
                <i class="ph ph-check-circle icon-xl" aria-hidden="true"></i>
              }
              @case ('error') {
                <i class="ph ph-x-circle icon-xl" aria-hidden="true"></i>
              }
              @case ('danger') {
                <i class="ph ph-trash icon-xl" aria-hidden="true"></i>
              }
              @case ('warning') {
                <i class="ph ph-warning icon-xl" aria-hidden="true"></i>
              }
              @case ('question') {
                <i class="ph ph-question icon-xl" aria-hidden="true"></i>
              }
              @default {
                <i class="ph ph-info icon-xl" aria-hidden="true"></i>
              }
            }
          </div>

          <h2 class="title" [id]="'dlg-title-' + d.id">{{ d.title }}</h2>
          @if (d.text) {
            <p class="text" [id]="'dlg-text-' + d.id">{{ d.text }}</p>
          }

          <div class="actions">
            @if (d.showCancel) {
              <button #cancelBtn type="button" class="btn ghost" (click)="dialog.close(false)">{{ d.cancelText }}</button>
            }
            <button #confirmBtn type="button" class="btn primary" (click)="dialog.close(true)">{{ d.confirmText }}</button>
          </div>

          @if (d.autoClose) {
            <span class="timer" aria-hidden="true"></span>
          }
        </section>
      </div>
    }
  `,
  styleUrl: './dialog-host.component.scss',
})
export class DialogHostComponent {
  protected readonly dialog = inject(DialogService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');
  private readonly confirmBtn = viewChild<ElementRef<HTMLButtonElement>>('confirmBtn');
  private readonly cancelBtn = viewChild<ElementRef<HTMLButtonElement>>('cancelBtn');

  /** Where focus was before the dialog opened; it goes back there afterwards. */
  private returnFocus: HTMLElement | null = null;
  private inerted: HTMLElement[] = [];

  constructor() {
    effect(() => {
      const d = this.dialog.current();
      untracked(() => {
        if (d) this.opened(d.kind === 'danger');
        else this.closed();
      });
    });
  }

  private opened(destructive: boolean): void {
    if (!this.returnFocus) {
      const active = document.activeElement;
      this.returnFocus = active instanceof HTMLElement && active !== document.body ? active : null;
    }
    // Everything behind the dialog is out of reach for the keyboard and screen readers while it is open.
    this.setBackgroundInert(true);
    // Primary action first (Enter confirms); for destructive dialogs the safe choice, Cancel.
    queueMicrotask(() => {
      const target = destructive ? this.cancelBtn() ?? this.confirmBtn() : this.confirmBtn();
      target?.nativeElement.focus();
    });
  }

  private closed(): void {
    this.setBackgroundInert(false);
    const back = this.returnFocus;
    this.returnFocus = null;
    if (back?.isConnected) queueMicrotask(() => back.focus());
  }

  private setBackgroundInert(on: boolean): void {
    if (!on) {
      for (const el of this.inerted) el.inert = false;
      this.inerted = [];
      return;
    }
    const parent = this.host.nativeElement.parentElement;
    if (!parent || this.inerted.length) return;
    for (const el of Array.from(parent.children) as HTMLElement[]) {
      if (el === this.host.nativeElement || el.inert || el.tagName === 'APP-TOAST-HOST') continue;
      el.inert = true;
      this.inerted.push(el);
    }
  }

  /** Keeps Tab inside the dialog. */
  protected onTab(event: Event): void {
    const panel = this.panel()?.nativeElement;
    if (!this.dialog.current() || !panel) return;
    const buttons = Array.from(panel.querySelectorAll<HTMLElement>('button:not([disabled])'));
    if (buttons.length === 0) return;
    const e = event as KeyboardEvent;
    const index = buttons.indexOf(document.activeElement as HTMLElement);
    const next = e.shiftKey ? (index <= 0 ? buttons.length - 1 : index - 1) : (index + 1) % buttons.length;
    buttons[next].focus();
    e.preventDefault();
  }

  protected onEscape(): void {
    if (this.dialog.current()) this.dialog.close(false);
  }
}