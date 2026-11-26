import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { CrBoxesComponent } from '@shared/components/cr-boxes/cr-boxes.component';
import { SectionCPersonsFacade } from './section-c-persons.facade';
import { FormIssuesComponent } from '@shared/components/form-issues/form-issues.component';

@Component({
  selector: 'app-section-c-persons',
  imports: [FormIssuesComponent, CrBoxesComponent, NgTemplateOutlet],
  providers: [SectionCPersonsFacade],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-c-persons.component.html',
  styleUrl: './section-c-persons.component.scss',
})
export class SectionCPersonsComponent {
  protected readonly facade = inject(SectionCPersonsFacade);
}