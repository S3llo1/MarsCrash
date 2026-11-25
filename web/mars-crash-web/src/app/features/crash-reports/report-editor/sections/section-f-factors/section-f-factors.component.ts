import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { CrBoxesComponent } from '../../../../../shared/components/cr-boxes/cr-boxes.component';
import { SectionFFactorsFacade } from './section-f-factors.facade';

@Component({
  selector: 'app-section-f-factors',
  imports: [CrBoxesComponent],
  providers: [SectionFFactorsFacade],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-f-factors.component.html',
  styleUrl: './section-f-factors.component.scss',
})
export class SectionFFactorsComponent {
  protected readonly facade = inject(SectionFFactorsFacade);
}