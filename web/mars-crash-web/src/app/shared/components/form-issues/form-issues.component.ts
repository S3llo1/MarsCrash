import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormIssue } from '@core/validation/cr1-validators';

/** "Fix these before saving" list, shown above a section's Save button. Announced to screen readers. */
@Component({
  selector: 'app-form-issues',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (issues().length) {
      <div class="issues" role="alert">
        <strong>
          <i class="ph ph-warning-circle icon-sm" aria-hidden="true"></i>
          {{ issues().length === 1 ? 'Fix this before saving' : 'Fix these ' + issues().length + ' things before saving' }}
        </strong>
        <ul>
          @for (i of issues(); track $index) { <li [attr.data-field]="i.field">{{ i.message }}</li> }
        </ul>
      </div>
    }
  `,
  styles: [`
    .issues {
      margin: 0.6rem 0.9rem 0;
      padding: 0.6rem 0.8rem;
      font-size: var(--ui-text-sm);
      color: var(--ui-ink);
      background: var(--ui-red-soft, #f8e9e7);
      border: 1px solid #e2b3ab;
      border-left: 3px solid var(--ui-red);
      border-radius: var(--ui-radius-control);

      strong { display: flex; align-items: center; gap: 6px; color: var(--ui-red); }
      ul { margin: 0.35rem 0 0; padding-left: 1.2rem; display: grid; gap: 2px; }
    }
  `],
})
export class FormIssuesComponent {
  readonly issues = input<FormIssue[]>([]);
}
