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
        <div class="backdrop"></div>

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