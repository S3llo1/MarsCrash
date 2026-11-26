import { ChangeDetectionStrategy, Component, inject, signal, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { CrBoxesComponent } from '@shared/components/cr-boxes/cr-boxes.component';
import { SectionGOfficialFacade } from './section-g-official.facade';
import { SignaturePadComponent } from '@shared/components/signature-pad/signature-pad.component';
import { FormIssuesComponent } from '@shared/components/form-issues/form-issues.component';

@Component({
  selector: 'app-section-g-official',
  imports: [FormIssuesComponent, DatePipe, CrBoxesComponent, SignaturePadComponent],
  providers: [SectionGOfficialFacade],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-g-official.component.html',
  styleUrl: './section-g-official.component.scss',
})
export class SectionGOfficialComponent {
  protected readonly facade = inject(SectionGOfficialFacade);

  private readonly inspectedSig = viewChild<SignaturePadComponent>('inspectedSig');
  private readonly completedSig = viewChild<SignaturePadComponent>('completedSig');

  protected readonly dragOver = signal(false);

  protected async saveOfficial(): Promise<void> {
    await this.facade.saveOfficial({
      InspectedBySignature: (await this.inspectedSig()?.toBlob()) ?? null,
      CompletedBySignature: (await this.completedSig()?.toBlob()) ?? null,
    });
    this.inspectedSig()?.clear();
    this.completedSig()?.clear();
  }

  protected onDragOver(e: DragEvent): void {
    e.preventDefault();
    this.dragOver.set(true);
  }

  protected onDrop(e: DragEvent): void {
    e.preventDefault();
    this.dragOver.set(false);
    const file = e.dataTransfer?.files?.[0];
    if (file) void this.facade.uploadFile(file);
  }
}