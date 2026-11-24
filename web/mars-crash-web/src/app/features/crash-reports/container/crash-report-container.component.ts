import { Component, effect, inject, input, untracked } from '@angular/core';
import { CrashReportStore } from '../store/crash-report.store';
import { CrashReportContainerFacade } from './crash-report-container.facade';
import { SectionEPedestriansComponent } from './sections/section-e-pedestrians/section-e-pedestrians.component';
import { SectionFFactorsComponent } from './sections/section-f-factors/section-f-factors.component';
import { SectionGOfficialComponent } from './sections/section-g-official/section-g-official.component';
import { SectionALocationComponent } from './sections/section-a-location/section-a-location.component';
import { SectionBVehiclesComponent } from './sections/section-b-vehicles/section-b-vehicles.component';
import { SectionCPersonsComponent } from './sections/section-c-persons/section-c-persons.component';
import { SectionDEnvironmentComponent } from './sections/section-d-environment/section-d-environment.component';

@Component({
  selector: 'app-crash-report-container',
  providers: [CrashReportStore, CrashReportContainerFacade],
  imports: [
    SectionALocationComponent,
    SectionBVehiclesComponent,
    SectionCPersonsComponent,
    SectionDEnvironmentComponent,
    SectionEPedestriansComponent,
    SectionFFactorsComponent,
    SectionGOfficialComponent,
  ],
  templateUrl: './crash-report-container.component.html',
  styleUrl: './crash-report-container.component.scss',
})
export class CrashReportContainerComponent {
  protected readonly facade = inject(CrashReportContainerFacade);
  readonly id = input.required<string>();

  constructor() {
    effect(() => {
      const reportId = this.id();
      untracked(() => void this.facade.init(reportId));
    });
  }
}