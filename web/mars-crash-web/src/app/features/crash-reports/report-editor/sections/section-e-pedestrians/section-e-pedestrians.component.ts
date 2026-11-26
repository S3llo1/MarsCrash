import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { CrBoxesComponent } from '@shared/components/cr-boxes/cr-boxes.component';
import { SectionEPedestriansFacade } from './section-e-pedestrians.facade';
import { FormIssuesComponent } from '@shared/components/form-issues/form-issues.component';

@Component({
  selector: 'app-section-e-pedestrians',
  imports: [FormIssuesComponent, CrBoxesComponent, NgTemplateOutlet],
  providers: [SectionEPedestriansFacade],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-e-pedestrians.component.html',
  styleUrl: './section-e-pedestrians.component.scss',
})
export class SectionEPedestriansComponent {
  protected readonly facade = inject(SectionEPedestriansFacade);
}