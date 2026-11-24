import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { CrBoxesComponent } from '../../../../../shared/components/cr-boxes/cr-boxes.component';
import { SectionBVehiclesFacade } from './section-b-vehicles.facade';

interface CarZone {
  code: string;
  x: number;
  y: number;
  w: number;
  h: number;
  body?: boolean; // inside the car outline (bonnet / roof / boot)
}

/** Top-down car exactly as printed on CR1 page 2: front on the left, zones 1–13. */
const CAR_ZONES: CarZone[] = [
  { code: '1', x: 20, y: 8, w: 80, h: 36 },
  { code: '2', x: 100, y: 8, w: 80, h: 36 },
  { code: '3', x: 180, y: 8, w: 80, h: 36 },
  { code: '4', x: 260, y: 8, w: 80, h: 36 },
  { code: '10', x: 14, y: 50, w: 52, h: 90 },
  { code: '5', x: 294, y: 50, w: 52, h: 90 },
  { code: '9', x: 20, y: 146, w: 80, h: 36 },
  { code: '8', x: 100, y: 146, w: 80, h: 36 },
  { code: '7', x: 180, y: 146, w: 80, h: 36 },
  { code: '6', x: 260, y: 146, w: 80, h: 36 },
  { code: '11', x: 72, y: 50, w: 70, h: 90, body: true },
  { code: '12', x: 142, y: 50, w: 86, h: 90, body: true },
  { code: '13', x: 228, y: 50, w: 60, h: 90, body: true },
];

@Component({
  selector: 'app-section-b-vehicles',
  imports: [CrBoxesComponent],
  providers: [SectionBVehiclesFacade],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './section-b-vehicles.component.html',
  styleUrl: './section-b-vehicles.component.scss',
})
export class SectionBVehiclesComponent {
  protected readonly facade = inject(SectionBVehiclesFacade);
  protected readonly carZones = CAR_ZONES;
}