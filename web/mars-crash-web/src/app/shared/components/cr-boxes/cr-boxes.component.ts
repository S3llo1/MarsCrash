import { ChangeDetectionStrategy, Component, booleanAttribute, input, model } from '@angular/core';

/**
 * CR1-style "block letter" field: one real <input> rendered over a row of paper cells.
 * - [cells]="n"  → exactly n cells (maxlength = n)
 * - no [cells]   → fills the remaining row width, snapped to whole cells
 */
@Component({
  selector: 'app-cr-boxes',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.fill]': '!cells()',
    '[style.--cells]': 'cells()',
  },
  template: `
    <div class="track">
      <input
        [value]="value()"
        [attr.maxlength]="cells()"
        [attr.inputmode]="numeric() ? 'numeric' : null"
        [readOnly]="readonly()"
        autocomplete="off"
        spellcheck="false"
        (input)="onInput($any($event.target))" />
    </div>
  `,
  styleUrl: './cr-boxes.component.scss',
})
export class CrBoxesComponent {
  readonly value = model<string>('');
  readonly cells = input<number | null>(null);
  readonly numeric = input(false, { transform: booleanAttribute });
  readonly readonly = input(false, { transform: booleanAttribute });

  protected onInput(el: HTMLInputElement): void {
    const next = this.numeric() ? el.value.replace(/\D/g, '') : el.value;
    if (next !== el.value) el.value = next;
    this.value.set(next);
  }
}