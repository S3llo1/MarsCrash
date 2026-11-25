import { Component, effect, inject, input, untracked } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HasUnsavedChanges } from '@core/ui/unsaved-changes.guard';
import { CrashReportStore } from '../data-access/crash-report.store';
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
    DatePipe,
    SectionALocationComponent,
    SectionBVehiclesComponent,
    SectionCPersonsComponent,
    SectionDEnvironmentComponent,
    SectionEPedestriansComponent,
    SectionFFactorsComponent,
    SectionGOfficialComponent,
  ],
  host: { '(window:beforeunload)': 'onBeforeUnload($event)' },
  templateUrl: './crash-report-container.component.html',
  styleUrl: './crash-report-container.component.scss',
})
export class CrashReportContainerComponent implements HasUnsavedChanges {
  protected readonly facade = inject(CrashReportContainerFacade);
  readonly id = input.required<string>();

  constructor() {
    effect(() => {
      const reportId = this.id();
      untracked(() => void this.facade.init(reportId));
    });
  }

  /** Leaving inside the app (route guard). */
  canLeave(): Promise<boolean> {
    return this.facade.confirmLeave();
  }

  /** Closing or reloading the tab: the browser shows its own "Leave site?" prompt. */
  protected onBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.facade.store.dirtySections().length > 0) event.preventDefault();
  }
}