import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { DialogService } from '@core/ui/dialog.service';
import { CrashReportStore } from '@features/crash-reports/data-access/crash-report.store';
import { ID_TYPES } from '../cr1-options';
import { FormIssue, validatePersons, validateSectionA, validateSectionB, validateSectionF, validateSectionG } from '@core/validation/cr1-validators';

export type FactorCategory = 'Human' | 'Vehicle' | 'RoadEnvironmental';

export interface FactorDef {
  category: FactorCategory;
  code: string;
  label: string;
}

export interface WitnessFormModel {
  surnameAndInitials: string;
  idType: string;
  idNumber: string;
  workOrContactAddress: string;
  workOrContactAddressLine2: string;
  postalCode: string;
  cellOrOtherPhone: string;
  otherPhone: string;
  otherPhoneType: string; // H | W
}

/** "Other: ____" line at the bottom of each printed column. */
export const OTHER_CODES: Record<FactorCategory, string> = {
  Human: 'HUMAN_OTHER',
  Vehicle: 'VEHICLE_OTHER',
  RoadEnvironmental: 'ROAD_OTHER',
};

@Injectable()
export class SectionFFactorsFacade {
  readonly store = inject(CrashReportStore);
  private readonly dialog = inject(DialogService);

  readonly selectedCodes = signal<string[]>([]);
  readonly majorCode = signal<string | null>(null);
  readonly otherSpecify = signal<Record<string, string>>({});
  readonly witnesses = signal<WitnessFormModel[]>([]);

  readonly idTypes = ID_TYPES;
  readonly otherCodes = OTHER_CODES;

  // ── CR1 page 4 lists, in printed order. Existing codes kept so saved reports still match. ──
  readonly humanFactors: FactorDef[] = [
    { category: 'Human', code: 'CELL_PHONE_USAGE', label: 'Cell phone holding / usage' },
    { category: 'Human', code: 'DISREGARD_RED_TRAFFIC_LIGHT', label: 'Disregard for red traffic lights' },
    { category: 'Human', code: 'DISREGARD_STOP_SIGN', label: 'Disregard for stop sign' },
    { category: 'Human', code: 'DISREGARD_YIELD_SIGN', label: 'Disregard for yield sign' },
    { category: 'Human', code: 'FATIGUE_SLEEP', label: 'Fatigue: driver falling asleep' },
    { category: 'Human', code: 'FOLLOWED_TOO_CLOSELY', label: 'Followed vehicle too closely' },
    { category: 'Human', code: 'HIT_AND_RUN', label: 'Hit and run' },
    { category: 'Human', code: 'JAY_WALKING', label: 'Jay-walking pedestrian' },
    { category: 'Human', code: 'OVERTOOK_ONCOMING', label: 'Overtook in face of oncoming traffic' },
    { category: 'Human', code: 'OVERTOOK_BARRIER_LINE', label: 'Overtook across barrier line' },
    { category: 'Human', code: 'SPEED_TOO_HIGH', label: 'Speed too high for circumstances' },
    { category: 'Human', code: 'TURNED_IN_FRONT', label: 'Turned in front of oncoming traffic' },
    { category: 'Human', code: 'U_TURN', label: 'U-turn' },
    { category: 'Human', code: OTHER_CODES.Human, label: 'Other' },
  ];

  readonly vehicleFactors: FactorDef[] = [
    { category: 'Vehicle', code: 'BICYCLE_NO_REAR_REFLECTORS', label: 'Bicycle no rear reflectors' },
    { category: 'Vehicle', code: 'BICYCLE_NO_HEAD_LAMP', label: 'Bicycle no head lamp' },
    { category: 'Vehicle', code: 'BRAKES_FAULTY', label: 'Brakes faulty' },
    { category: 'Vehicle', code: 'BRAKE_LIGHTS_DIRTY', label: 'Brakes: lights dirty' },
    { category: 'Vehicle', code: 'CHEVRONS_DIRTY', label: 'Chevrons: dirty' },
    { category: 'Vehicle', code: 'CHEVRONS_NO_REFLECTIVE', label: 'Chevrons: no reflective stripes' },
    { category: 'Vehicle', code: 'HEADLIGHTS_BLINDING', label: 'Headlights blinding' },
    { category: 'Vehicle', code: 'HEADLIGHTS_FAULTY', label: 'Headlights faulty' },
    { category: 'Vehicle', code: 'HEADLIGHTS_NOT_ON', label: 'Headlights not switched on' },
    { category: 'Vehicle', code: 'OVERLOAD_CARGO', label: 'Overload: cargo' },
    { category: 'Vehicle', code: 'OVERLOAD_PASSENGERS', label: 'Overload: passengers' },
    { category: 'Vehicle', code: 'STEERING_FAULTY', label: 'Steering: faulty' },
    { category: 'Vehicle', code: 'TYRES_BURST', label: 'Tyres: burst prior to accident' },
    { category: 'Vehicle', code: 'TYRES_SMOOTH', label: 'Tyres: smooth' },
    { category: 'Vehicle', code: OTHER_CODES.Vehicle, label: 'Other' },
  ];

  readonly roadFactors: FactorDef[] = [
    { category: 'RoadEnvironmental', code: 'ANIMALS_STRAY', label: 'Animals: stray / wild' },
    { category: 'RoadEnvironmental', code: 'BLIND_CORNER', label: 'Blind corner' },
    { category: 'RoadEnvironmental', code: 'BLIND_RISE', label: 'Blind rise' },
    { category: 'RoadEnvironmental', code: 'LIGHTING_POOR', label: 'Lighting: poor' },
    { category: 'RoadEnvironmental', code: 'ROAD_MARKINGS_POOR', label: 'Road markings poor / inadequate / none' },
    { category: 'RoadEnvironmental', code: 'TRAFFIC_LANE_NARROW', label: 'Road traffic lane narrow' },
    { category: 'RoadEnvironmental', code: 'ROAD_SIGNS_POOR', label: 'Road signs poor / inadequate / none' },
    { category: 'RoadEnvironmental', code: 'ROAD_SURFACE_POOR', label: 'Road surface poor' },
    { category: 'RoadEnvironmental', code: 'ROAD_SURFACE_WET', label: 'Road surface wet / slippery' },
    { category: 'RoadEnvironmental', code: 'ROAD_WORKS', label: 'Road works' },
    { category: 'RoadEnvironmental', code: 'SHARP_BEND', label: 'Sharp bend' },
    { category: 'RoadEnvironmental', code: 'TRAFFIC_LIGHTS_DEFECTIVE', label: 'Traffic lights defective' },
    { category: 'RoadEnvironmental', code: 'VISIBILITY_POOR', label: 'Visibility poor' },
    { category: 'RoadEnvironmental', code: 'VISIBILITY_SMOKE_FOG_RAIN', label: 'Visibility smoke / fog / rain / etc.' },
    { category: 'RoadEnvironmental', code: OTHER_CODES.RoadEnvironmental, label: 'Other' },
  ];

  readonly columns = [
    { title: 'Human factors', factors: this.humanFactors },
    { title: 'Vehicle factors', factors: this.vehicleFactors },
    { title: 'Road & environmental factors', factors: this.roadFactors },
  ];

  private readonly allDefs = [...this.humanFactors, ...this.vehicleFactors, ...this.roadFactors];

  readonly majorLabel = computed(() => this.allDefs.find(d => d.code === this.majorCode())?.label ?? null);

  /** Witnesses two per row, like the printed form. */
  readonly witnessPairs = computed(() => {
    const out: number[][] = [];
    for (let i = 0; i < this.witnesses().length; i += 2) {
      out.push([i, i + 1].filter(n => n < this.witnesses().length));
    }
    return out;
  });

  constructor() {
    effect(() => {
      const r = this.store.report();
      if (!r) return;
      untracked(() => {
        // Unsaved typing wins over a reload (e.g. the reload after an upload): never overwrite it.
        if (this.store.dirtySections().includes('F')) return;
        const factors = r.contributoryFactors ?? [];
        this.selectedCodes.set(factors.map((f: any) => f.factorCode));
        const major = factors.find((f: any) => f.isMajorFactor);
        this.majorCode.set(major ? major.factorCode : null);
        this.otherSpecify.set(Object.fromEntries(
          factors.filter((f: any) => f.otherSpecify).map((f: any) => [f.factorCode, f.otherSpecify]),
        ));

        this.witnesses.set((r.witnesses ?? []).map((w: any) => ({
          surnameAndInitials: w.surnameAndInitials ?? '',
          idType: w.idType ?? 'SA ID',
          idNumber: w.idNumber ?? '',
          workOrContactAddress: w.workOrContactAddress ?? '',
          workOrContactAddressLine2: w.workOrContactAddressLine2 ?? '',
          postalCode: w.postalCode ?? '',
          cellOrOtherPhone: w.cellOrOtherPhone ?? '',
          otherPhone: w.otherPhone ?? '',
          otherPhoneType: w.otherPhoneType ?? '',
        })));
      });
    });
  }

  isSelected(code: string): boolean {
    return this.selectedCodes().includes(code);
  }

  toggleFactor(code: string): void {
    const curr = this.selectedCodes();
    if (curr.includes(code)) {
      this.selectedCodes.set(curr.filter(c => c !== code));
      if (this.majorCode() === code) this.majorCode.set(null);
      this.otherSpecify.update(o => Object.fromEntries(Object.entries(o).filter(([k]) => k !== code)));
    } else {
      this.selectedCodes.set([...curr, code]);
    }
    this.store.markDirty('F');
  }

  /** Encircle ONE major factor; it is ticked as well. Encircling it again removes the circle. */
  toggleMajor(code: string): void {
    if (this.majorCode() === code) {
      this.majorCode.set(null);
    } else {
      if (!this.isSelected(code)) this.selectedCodes.update(c => [...c, code]);
      this.majorCode.set(code);
    }
    this.store.markDirty('F');
  }

  setOtherSpecify(code: string, text: string): void {
    this.otherSpecify.update(o => ({ ...o, [code]: text }));
    this.store.markDirty('F');
  }

  addWitness(): void {
    this.witnesses.update(w => [...w, this.emptyWitness()]);
    this.store.markDirty('F');
  }

  async removeWitness(idx: number): Promise<void> {
    const w = this.witnesses()[idx];
    if (!w) return;
    const ok = await this.dialog.confirmDanger({
      title: `Remove witness ${idx + 1}?`,
      text: w.surnameAndInitials.trim() ? `${w.surnameAndInitials.trim()}'s details will be removed from this report.` : 'This witness will be removed from this report.',
      confirmText: 'Remove witness',
    });
    if (!ok) return;
    this.witnesses.update(list => list.filter((_, i) => i !== idx));
    this.store.markDirty('F');
  }

  updateWitness<K extends keyof WitnessFormModel>(idx: number, key: K, val: string): void {
    this.witnesses.update(list => list.map((w, i) => (i === idx ? { ...w, [key]: val } : w)));
    this.store.markDirty('F');
  }

  async save(): Promise<void> {
    const issues = validateSectionF(this.majorCode() ? 1 : 0, this.witnesses().map(w => ({
      surnameAndInitials: w.surnameAndInitials, idType: w.idType, idNumber: w.idNumber ?? '', cellOrOtherPhone: w.cellOrOtherPhone ?? '',
    })));
    this.store.setIssues('F', issues);
    if (issues.length) return;
    const factors = this.selectedCodes().map(code => {
      const def = this.allDefs.find(d => d.code === code);
      return {
        category: def?.category ?? 'Human',
        factorCode: code,
        isMajorFactor: this.majorCode() === code,
        otherSpecify: this.otherSpecify()[code] || null,
      };
    });

    await this.store.saveSection('F', {
      factors,
      witnesses: this.witnesses()
        .filter(w => w.surnameAndInitials.trim().length > 0)
        .map(w => ({
          surnameAndInitials: w.surnameAndInitials,
          idType: w.idType || 'SA ID',
          idNumber: w.idNumber || null,
          workOrContactAddress: w.workOrContactAddress || null,
          workOrContactAddressLine2: w.workOrContactAddressLine2 || null,
          postalCode: w.postalCode || null,
          cellOrOtherPhone: w.cellOrOtherPhone || null,
          otherPhone: w.otherPhone || null,
          otherPhoneType: w.otherPhoneType || null,
        })),
    });
  }

  private emptyWitness(): WitnessFormModel {
    return {
      surnameAndInitials: '', idType: 'SA ID', idNumber: '',
      workOrContactAddress: '', workOrContactAddressLine2: '', postalCode: '',
      cellOrOtherPhone: '', otherPhone: '', otherPhoneType: '',
    };
  }
}