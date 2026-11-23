import { ChangeDetectionStrategy, Component, ElementRef, effect, inject, viewChild } from '@angular/core';
import { DialogService } from '../../core/ui/dialog.service';

/** Renders DialogService popups. Place once, e.g. in app.component.html. */
@Component({
  selector: 'app-dialog-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(document:keydown.escape)': 'onEscape()',
  },
  template: `
    @if (dialog.current(); as d) {
      <div class="overlay">
        <div class="backdrop" (click)="dialog.close(false)"></div>

        <section
          class="panel"
          [attr.data-kind]="d.kind"
          role="alertdialog"
          aria-modal="true"
          [attr.aria-labelledby]="'dlg-title-' + d.id"
          [attr.aria-describedby]="d.text ? 'dlg-text-' + d.id : null">

          <div class="icon" aria-hidden="true">
            @switch (d.kind) {
              @case ('success') {
                <svg viewBox="0 0 52 52"><circle class="ring" cx="26" cy="26" r="23" /><path class="mark draw" d="M15 27l7.5 7.5L37.5 19" /></svg>
              }
              @case ('error') {
                <svg viewBox="0 0 52 52"><circle class="ring" cx="26" cy="26" r="23" /><path class="mark draw" d="M18 18l16 16M34 18L18 34" /></svg>
              }
              @case ('danger') {
                <svg viewBox="0 0 52 52"><circle class="ring" cx="26" cy="26" r="23" /><path class="mark" d="M18 20h16M23 20v-3h6v3M20 20l1.2 15h9.6L32 20" /></svg>
              }
              @case ('warning') {
                <svg viewBox="0 0 52 52"><circle class="ring" cx="26" cy="26" r="23" /><path class="mark" d="M26 15v13M26 35v.5" /></svg>
              }
              @case ('question') {
                <svg viewBox="0 0 52 52"><circle class="ring" cx="26" cy="26" r="23" /><path class="mark" d="M20.5 21a5.5 5.5 0 1 1 7.7 5c-1.4.6-2.2 1.6-2.2 3.1V30M26 35v.5" /></svg>
              }
              @default {
                <svg viewBox="0 0 52 52"><circle class="ring" cx="26" cy="26" r="23" /><path class="mark" d="M26 24v11M26 17v.5" /></svg>
              }
            }
          </div>

          <h2 class="title" [id]="'dlg-title-' + d.id">{{ d.title }}</h2>
          @if (d.text) {
            <p class="text" [id]="'dlg-text-' + d.id">{{ d.text }}</p>
          }

          <div class="actions">
            @if (d.showCancel) {
              <button type="button" class="btn ghost" (click)="dialog.close(false)">{{ d.cancelText }}</button>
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
  private readonly confirmBtn = viewChild<ElementRef<HTMLButtonElement>>('confirmBtn');

  constructor() {
    // Focus the primary action whenever a dialog opens (Enter confirms, Tab reaches Cancel)
    effect(() => this.confirmBtn()?.nativeElement.focus());
  }

  protected onEscape(): void {
    if (this.dialog.current()) this.dialog.close(false);
  }
}