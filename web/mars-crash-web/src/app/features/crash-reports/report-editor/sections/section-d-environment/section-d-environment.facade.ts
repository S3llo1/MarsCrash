import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { CrashReportStore } from '@features/crash-reports/data-access/crash-report.store';
import { CodeOption } from '../cr1-options';

export interface EnvironmentFormModel {
  lightConditionCode: string;
  weatherCodes: string[];
  weatherOther: string;
  obstructionCode: string;
  obstructionOther: string;
  overtakingControlCode: string;
  trafficControlTypeCode: string;
  trafficControlSpecify: string;
  roadSignsConditionCode: string;
  roadSignsOther: string;
  roadMarkingVisibilityCode: string;
  crashTypeCode: string;
  crashTypeSpecify: string;
  isHitAndRun: boolean | null;
  roadFunctionalClassCode: string;
  roadFunctionalOther: string;
  junctionTypeCode: string;
  roadLayoutCode: string;
  roadSurfaceTypeCode: string;
  roadSurfaceQualityCode: string;
  roadSurfaceConditionCode: string;
  briefDescription: string;
}

/** Codes whose printed option carries a "Specify" box. */
const SPECIFY: Partial<Record<keyof EnvironmentFormModel, { codes: string[]; field: keyof EnvironmentFormModel }>> = {
  obstructionCode: { codes: ['98'], field: 'obstructionOther' },
  trafficControlTypeCode: { codes: ['12'], field: 'trafficControlSpecify' },
  roadSignsConditionCode: { codes: ['98'], field: 'roadSignsOther' },
  crashTypeCode: { codes: ['11', '12'], field: 'crashTypeSpecify' },
  roadFunctionalClassCode: { codes: ['98'], field: 'roadFunctionalOther' },
};

@Injectable()
export class SectionDEnvironmentFacade {
  readonly store = inject(CrashReportStore);

  readonly form = signal<EnvironmentFormModel>(this.empty());
  readonly roadGrades = signal<Record<string, string>>({}); // vehicleLetter → grade code
  readonly hasSketchDrawn = signal(false);

  readonly vehicleLetters = computed(() => {
    const saved = this.store.savedVehicles().map(v => v.vehicleLetter);
    return saved.length ? saved : ['A'];
  });

  // ── CR1 page 2 option lists (codes exactly as printed) ──
  readonly lightConditions: CodeOption[] = [
    { code: '1', label: 'Daylight (N/A)' }, { code: '2', label: 'Night + Street lights' },
    { code: '3', label: 'Night + NO street lights' }, { code: '4', label: 'Sunset' },
    { code: '5', label: 'Sunrise' }, { code: '99', label: 'Unknown' },
  ];
  readonly weatherOptions: CodeOption[] = [
    { code: '1', label: 'Clear' }, { code: '2', label: 'Mist / Fog' }, { code: '3', label: 'Rain' },
    { code: '4', label: 'Overcast' }, { code: '5', label: 'Sleet / Hail' }, { code: '6', label: 'Snow' },
    { code: '7', label: 'Dust' }, { code: '8', label: 'Smog / Smoke' }, { code: '99', label: 'Unknown' },
    { code: '98', label: 'Other' },
  ];
  readonly obstructions: CodeOption[] = [
    { code: '1', label: 'Crash site' }, { code: '2', label: 'Roadworks' }, { code: '3', label: 'Roadblock' },
    { code: '4', label: 'None' }, { code: '98', label: 'Other' },
  ];
  readonly overtakingControls: CodeOption[] = [
    { code: '1', label: 'Barrier line' }, { code: '2', label: 'Road sign' }, { code: '3', label: 'None' },
  ];
  readonly roadGradeOptions: CodeOption[] = [
    { code: '1', label: 'Flat' }, { code: '2', label: 'Uphill' }, { code: '3', label: 'Downhill' },
    { code: '4', label: 'Steep uphill' }, { code: '5', label: 'Steep downhill' },
  ];
  readonly trafficControls: CodeOption[] = [
    { code: '1', label: 'Traffic signal (TS)' }, { code: '2', label: 'Stop sign' },
    { code: '3', label: 'Yield / Give Way sign or markings' }, { code: '4', label: 'Officer' },
    { code: '5', label: 'Uncontrolled junction' }, { code: '6', label: 'Boom' },
    { code: '7', label: 'Pedestrian crossing' }, { code: '8', label: 'Barrier line' },
    { code: '9', label: 'Officer & traffic signal' }, { code: '10', label: 'Not at junction, crossing or barrier line' },
    { code: '11', label: "All TS's out of order" }, { code: '12', label: "Some TS's out of order" },
    { code: '13', label: "Flashing TS's" },
  ];
  readonly roadSignsConditions: CodeOption[] = [
    { code: '1', label: 'Visible' }, { code: '2', label: 'Not visible' }, { code: '3', label: 'Damaged' },
    { code: '4', label: 'Road signs missing' }, { code: '88', label: 'N/A' }, { code: '98', label: 'Other' },
  ];
  readonly roadMarkingVisibility: CodeOption[] = [
    { code: '1', label: 'Good' }, { code: '2', label: 'Visible' },
    { code: '3', label: 'Not visible' }, { code: '88', label: 'Not applicable' },
  ];
  readonly crashTypes: CodeOption[] = [
    { code: '1', label: 'Head / rear end' }, { code: '2', label: 'Head on' },
    { code: '3', label: 'Sideswipe: opposite directions' }, { code: '4', label: 'Sideswipe: same direction' },
    { code: '5', label: 'Approach at angle – both travelling straight' }, { code: '6', label: 'Overturned' },
    { code: '7', label: 'Single vehicle left road' }, { code: '8', label: 'Crash with pedestrian' },
    { code: '9', label: 'Crash with bicyclist' }, { code: '10', label: 'Crash with train' },
    { code: '11', label: 'Crash with fixed object' }, { code: '12', label: 'Crash with animal' },
  ];
  readonly roadFunctionalClasses: CodeOption[] = [
    { code: '1', label: 'Freeway / Motorway' }, { code: '2', label: 'On/Off ramp' },
    { code: '3', label: 'Dual carriageway' }, { code: '4', label: 'Single carriageway (two way – no median)' },
    { code: '5', label: 'On-road parking / rank' }, { code: '6', label: 'Urban 1-way' },
    { code: '7', label: 'Urban 2-way' }, { code: '8', label: 'Outside build-up area' },
    { code: '9', label: 'Restricted road' }, { code: '10', label: 'Off-road parking / rank' },
    { code: '98', label: 'Other' }, { code: '99', label: 'Unknown' },
  ];
  readonly junctionTypes: CodeOption[] = [
    { code: '1', label: 'Cross roads' }, { code: '2', label: 'T-Junction' }, { code: '3', label: 'Staggered junction' },
    { code: '4', label: 'Y-junction' }, { code: '5', label: 'Circle' }, { code: '6', label: 'Level crossing' },
    { code: '7', label: 'Not a junction or crossing' }, { code: '8', label: 'On ramp / slipway' },
    { code: '9', label: 'Off-ramp / slipway' }, { code: '10', label: 'Pedestrian crossing' },
    { code: '11', label: 'Property driveway / access' }, { code: '98', label: 'Other' },
  ];
  readonly roadLayouts: CodeOption[] = [
    { code: '1', label: 'Straight' }, { code: '2', label: 'Slight bend' }, { code: '3', label: 'Sharp bend' },
  ];
  readonly roadSurfaceTypes: CodeOption[] = [
    { code: '1', label: 'Tarmac' }, { code: '2', label: 'Concrete' }, { code: '3', label: 'Gravel / Dirt' },
    { code: '4', label: 'Block pave' }, { code: '98', label: 'Other' },
  ];
  readonly roadSurfaceQualities: CodeOption[] = [
    { code: '1', label: 'Good' }, { code: '2', label: 'Bumpy' }, { code: '3', label: 'Pothole/s' },
    { code: '4', label: 'Cracks' }, { code: '5', label: 'Corrugated' }, { code: '98', label: 'Other' },
  ];
  readonly roadSurfaceConditions: CodeOption[] = [
    { code: '1', label: 'Dry' }, { code: '2', label: 'Wet' }, { code: '3', label: 'Damp' },
    { code: '4', label: 'Ice' }, { code: '5', label: 'Snow' }, { code: '6', label: 'Frost' },
    { code: '7', label: 'Slippery' }, { code: '8', label: 'Flooding' }, { code: '9', label: 'Loose gravel' },
  ];

  constructor() {
    effect(() => {
      const env = this.store.report()?.environment as any;
      if (!env) return;
      untracked(() => {
        // Unsaved typing wins over a reload (e.g. the reload after an upload): never overwrite it.
        if (this.store.dirtySections().includes('D')) return;
        const d = this.empty();
        this.form.set({
          lightConditionCode: env.lightConditionCode ?? d.lightConditionCode,
          weatherCodes: env.weatherConditions?.length
            ? env.weatherConditions.map((w: any) => w.weatherCode)
            : d.weatherCodes,
          weatherOther: env.weatherOther ?? '',
          obstructionCode: env.obstructionCode ?? d.obstructionCode,
          obstructionOther: env.obstructionOther ?? '',
          overtakingControlCode: env.overtakingControlCode ?? d.overtakingControlCode,
          trafficControlTypeCode: env.trafficControlTypeCode ?? d.trafficControlTypeCode,
          trafficControlSpecify: env.trafficControlSpecify ?? '',
          roadSignsConditionCode: env.roadSignsConditionCode ?? d.roadSignsConditionCode,
          roadSignsOther: env.roadSignsOther ?? '',
          roadMarkingVisibilityCode: env.roadMarkingVisibilityCode ?? d.roadMarkingVisibilityCode,
          crashTypeCode: env.crashTypeCode ?? d.crashTypeCode,
          crashTypeSpecify: env.crashTypeSpecify ?? '',
          isHitAndRun: env.isHitAndRun ?? null,
          roadFunctionalClassCode: env.roadFunctionalClassCode ?? d.roadFunctionalClassCode,
          roadFunctionalOther: env.roadFunctionalOther ?? '',
          junctionTypeCode: env.junctionTypeCode ?? d.junctionTypeCode,
          roadLayoutCode: env.roadLayoutCode ?? d.roadLayoutCode,
          roadSurfaceTypeCode: env.roadSurfaceTypeCode ?? d.roadSurfaceTypeCode,
          roadSurfaceQualityCode: env.roadSurfaceQualityCode ?? d.roadSurfaceQualityCode,
          roadSurfaceConditionCode: env.roadSurfaceConditionCode ?? d.roadSurfaceConditionCode,
          briefDescription: env.briefDescription ?? '',
        });
        this.roadGrades.set(
          Object.fromEntries((env.roadSegmentGrades ?? []).map((g: any) => [g.vehicleLetter, g.gradeCode])),
        );
      });
    });
  }

  set<K extends keyof EnvironmentFormModel>(key: K, value: EnvironmentFormModel[K]): void {
    this.form.update(f => {
      const next = { ...f, [key]: value };
      const spec = SPECIFY[key];
      if (spec && !spec.codes.includes(String(value))) (next as any)[spec.field] = '';
      return next;
    });
    this.store.markDirty('D');
  }

  /** True when `code` is the selected option of a single-choice group. */
  isSelected(key: keyof EnvironmentFormModel, code: string): boolean {
    return this.form()[key] === code;
  }

  /** True when the given option on a single-choice group needs its "Specify" box. */
  needsSpecify(key: keyof EnvironmentFormModel): boolean {
    const spec = SPECIFY[key];
    return !!spec && spec.codes.includes(String(this.form()[key]));
  }

  toggleWeather(code: string): void {
    const curr = this.form().weatherCodes;
    const next = curr.includes(code) ? curr.filter(c => c !== code) : [...curr, code];
    this.form.update(f => ({ ...f, weatherCodes: next, weatherOther: next.includes('98') ? f.weatherOther : '' }));
    this.store.markDirty('D');
  }

  setRoadGrade(vehicleLetter: string, code: string): void {
    this.roadGrades.update(g => ({ ...g, [vehicleLetter]: code }));
    this.store.markDirty('D');
  }

  async save(canvas: HTMLCanvasElement): Promise<void> {
    // Read the form before uploading: the upload reloads the report, which must not change what gets saved.
    const f = this.form();
    if (this.hasSketchDrawn()) {
      const blob = await new Promise<Blob | null>(res => canvas.toBlob(res, 'image/png'));
      if (blob) await this.store.uploadAttachment(blob, 'accident-sketch.png', 'AccidentSketch');
    }

    await this.store.saveSection('D', {
      trafficControlTypeCode: f.trafficControlTypeCode,
      trafficControlSpecify: f.trafficControlSpecify || null,
      roadSignsConditionCode: f.roadSignsConditionCode,
      roadSignsOther: f.roadSignsOther || null,
      roadMarkingVisibilityCode: f.roadMarkingVisibilityCode,
      crashTypeCode: f.crashTypeCode,
      crashTypeSpecify: f.crashTypeSpecify || null,
      isHitAndRun: f.isHitAndRun ?? false,
      roadFunctionalClassCode: f.roadFunctionalClassCode,
      roadFunctionalOther: f.roadFunctionalOther || null,
      junctionTypeCode: f.junctionTypeCode,
      roadLayoutCode: f.roadLayoutCode,
      roadSurfaceTypeCode: f.roadSurfaceTypeCode,
      roadSurfaceQualityCode: f.roadSurfaceQualityCode,
      roadSurfaceConditionCode: f.roadSurfaceConditionCode,
      lightConditionCode: f.lightConditionCode,
      obstructionCode: f.obstructionCode,
      obstructionOther: f.obstructionOther || null,
      overtakingControlCode: f.overtakingControlCode,
      briefDescription: f.briefDescription || null,
      weatherCodes: f.weatherCodes,
      weatherOther: f.weatherOther || null,
      roadSegmentGrades: Object.entries(this.roadGrades())
        .filter(([letter]) => this.vehicleLetters().includes(letter))
        .map(([vehicleLetter, gradeCode]) => ({ vehicleLetter, gradeCode })),
    });
  }

  /** Defaults match what the facade previously hard-coded, so existing reports behave the same. */
  private empty(): EnvironmentFormModel {
    return {
      lightConditionCode: '1', weatherCodes: ['1'], weatherOther: '',
      obstructionCode: '4', obstructionOther: '', overtakingControlCode: '3',
      trafficControlTypeCode: '1', trafficControlSpecify: '',
      roadSignsConditionCode: '1', roadSignsOther: '', roadMarkingVisibilityCode: '1',
      crashTypeCode: '1', crashTypeSpecify: '', isHitAndRun: null,
      roadFunctionalClassCode: '7', roadFunctionalOther: '', junctionTypeCode: '1', roadLayoutCode: '1',
      roadSurfaceTypeCode: '1', roadSurfaceQualityCode: '1', roadSurfaceConditionCode: '1',
      briefDescription: '',
    };
  }
}