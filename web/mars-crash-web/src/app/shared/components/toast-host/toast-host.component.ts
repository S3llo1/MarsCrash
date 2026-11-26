import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastService } from '@core/ui/toast.service';

/** Renders ToastService notices bottom-right. Screen readers hear them through the polite live region. */
@Component({
  selector: 'app-toast-host',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toast-stack" role="status" aria-live="polite">
      @for (t of toast.toasts(); track t.id) {
        <div class="toast toast--{{ t.kind }}">
          <i class="ph icon-sm" [class.ph-check-circle]="t.kind === 'success'" [class.ph-info]="t.kind === 'info'"
             [class.ph-warning-circle]="t.kind === 'error'" aria-hidden="true"></i>
          <span class="toast-text">{{ t.text }}</span>
          <button type="button" class="toast-close" aria-label="Dismiss" (click)="toast.dismiss(t.id)">
            <i class="ph ph-x icon-xs" aria-hidden="true"></i>
          </button>
        </div>
      }
    </div>
  `,
  styleUrl: './toast-host.component.scss',
})
export class ToastHostComponent {
  protected readonly toast = inject(ToastService);
}
