import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { SectionALocationFacade } from './section-a-location.facade';
import { CrBoxesComponent } from '../../../../../shared/components/cr-boxes/cr-boxes.component';

@Component({
  selector: 'app-section-a-location',
  imports: [CrBoxesComponent],
  providers: [SectionALocationFacade],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-a-location.component.html',
  styleUrl: './section-a-location.component.scss',
})
export class SectionALocationComponent {
  protected readonly facade = inject(SectionALocationFacade);
  protected readonly compass = ['N', 'S', 'E', 'W'] as const;
}