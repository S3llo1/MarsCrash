import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { CrBoxesComponent } from '@shared/components/cr-boxes/cr-boxes.component';
import { SectionBVehiclesFacade } from './section-b-vehicles.facade';
import { FormIssuesComponent } from '@shared/components/form-issues/form-issues.component';

interface CarZone {
  code: string;
  /** Centre of the printed zone number, in pixels of the 550 × 257 diagram image. */
  x: number;
  y: number;
  big?: boolean; // 11–13: the white discs on the bonnet, roof and boot
}

/** Zone numbers on the CR1 page 2 vehicle damage diagram (front on the left), as printed. */
const CAR_ZONES: CarZone[] = [
  { code: '1', x: 50, y: 47 }, { code: '2', x: 187, y: 22 }, { code: '3', x: 368, y: 27 }, { code: '4', x: 505, y: 48 },
  { code: '5', x: 510, y: 126 }, { code: '6', x: 510, y: 200 }, { code: '7', x: 370, y: 230 }, { code: '8', x: 185, y: 231 },
  { code: '9', x: 50, y: 200 }, { code: '10', x: 31, y: 127 },
  { code: '11', x: 122, y: 128, big: true }, { code: '12', x: 296, y: 130, big: true }, { code: '13', x: 445, y: 130, big: true },
];

@Component({
  selector: 'app-section-b-vehicles',
  imports: [FormIssuesComponent, CrBoxesComponent],
  providers: [SectionBVehiclesFacade],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-b-vehicles.component.html',
  styleUrl: './section-b-vehicles.component.scss',
})
export class SectionBVehiclesComponent {
  protected readonly facade = inject(SectionBVehiclesFacade);
  protected readonly carZones = CAR_ZONES;
}