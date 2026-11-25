import { DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { ReportAttachment } from '@core/models/mars-crash.models';
import { AdminStore, ago, humanise } from '../admin.store';
import { ReviewReportsFacade } from './review-reports.facade';

/** Review queue for whole reports: who submitted, what was captured, attachments, full form, decision. */
@Component({
  selector: 'app-admin-review-reports',
  imports: [RouterLink, DatePipe, DecimalPipe],
  providers: [ReviewReportsFacade],
  templateUrl: './review-reports.component.html',
  styleUrl: './review-reports.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown.escape)': 'onEscape()' },
})
export class ReviewReportsComponent {
  protected readonly facade = inject(ReviewReportsFacade);
  protected readonly store = inject(AdminStore);
  private readonly sanitizer = inject(DomSanitizer);

  protected readonly ago = ago;
  protected readonly humanise = humanise;

  /** Blob URLs we created ourselves (attachments, the generated CR1) are safe to frame. */
  protected trusted(url: string): SafeResourceUrl {
    return this.sanitizer.bypassSecurityTrustResourceUrl(url);
  }

  protected isImage(a: ReportAttachment): boolean {
    return a.contentType.startsWith('image/');
  }

  protected value(e: Event): string {
    return (e.target as HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement).value;
  }

  protected file(e: Event): File | undefined {
    const input = e.target as HTMLInputElement;
    const f = input.files?.[0];
    input.value = ''; // the same file can be chosen again
    return f;
  }

  protected onEscape(): void {
    if (this.facade.fullFormUrl()) this.facade.closeFullForm();
    else if (this.facade.preview()) this.facade.closePreview();
  }
}
