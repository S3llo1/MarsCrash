import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { LookupService } from '@core/api/lookup.service';
import { DialogService } from '@core/ui/dialog.service';
import { CrashReportStore } from '@features/crash-reports/data-access/crash-report.store';
import { toInt, joinLines, splitLines } from '../form-values';
import { CodeOption, ID_TYPES } from '../cr1-options';
import { FormIssue, validatePersons, validateSectionA, validateSectionB, validateSectionF, validateSectionG } from '@core/validation/cr1-validators';

export type PedestrianRole = 'Pedestrian' | 'Bicyclist';

export interface PedestrianFormModel {
  role: PedestrianRole;
  partyCode: string;

  // Page 3 — particulars
  idType: string;
  idNumber: string;
  age: string;
  idCountry: string;
  surname: string;
  initials: string;
  fullNames: string;
  homeAddressLine1: string;
  homeAddressLine2: string;
  cellPhone: string;
  otherPhone: string;
  otherPhoneType: string; // H | W
  populationGroupCode: string;
  genderCode: string;
  injurySeverityCode: string;
  ambulanceLine1: string;
  ambulanceLine2: string;
  helmetCode: string; // bicyclists only — SB/H code list
  liquorDrugSuspectedCode: string;
  liquorDrugTestedCode: string;

  // Page 4 — pedestrians and bicyclists
  positionCode: string;
  locationCode: string;
  movementCode: string; // Manoeuvre: facing traffic / back to traffic / crossing road
  actionCode: string;
  actionOther: string;
  clothingColourCode: string;
  clothingOther: string;
  pedestrianManoeuvreCode: string;
}

@Injectable()
export class SectionEPedestriansFacade {
  readonly store = inject(CrashReportStore);
  private readonly lookup = inject(LookupService);
  private readonly dialog = inject(DialogService);

  readonly persons = signal<PedestrianFormModel[]>([]);
  readonly severityOptions = computed<CodeOption[]>(() => this.lookup.lookups()?.categories['InjurySeverity'] ?? []);

  /** Two per row, like the printed form. */
  readonly pairs = computed(() => {
    const idxs = this.persons().map((_, i) => i);
    const out: number[][] = [];
    for (let i = 0; i < idxs.length; i += 2) out.push(idxs.slice(i, i + 2));
    return out;
  });

  // ── CR1 option lists (pages 3 & 4, codes as printed) ──
  readonly roles: PedestrianRole[] = ['Pedestrian', 'Bicyclist'];
  readonly idTypes = ID_TYPES;
  readonly populationGroups: CodeOption[] = [
    { code: '1', label: 'Black African' }, { code: '2', label: 'Coloured' }, { code: '3', label: 'Indian / Asian' },
    { code: '4', label: 'White' }, { code: '98', label: 'Other' }, { code: '99', label: 'Unknown' },
  ];
  readonly genders: CodeOption[] = [
    { code: '1', label: 'Male' }, { code: '2', label: 'Female' }, { code: '99', label: 'Unknown' },
  ];
  readonly helmetOptions: CodeOption[] = [
    { code: '3', label: 'H used' }, { code: '4', label: 'H not used' }, { code: '99', label: 'Unknown' },
  ];
  readonly yesNo: CodeOption[] = [
    { code: '1', label: 'Yes' }, { code: '2', label: 'No' },
  ];
  readonly positions: CodeOption[] = [
    { code: '1', label: 'Roadway' }, { code: '2', label: 'Sidewalk / Verge' },
    { code: '3', label: 'Shoulder of road' }, { code: '4', label: 'Median' },
  ];
  readonly locations: CodeOption[] = [
    { code: '1', label: 'Within marked crossing' }, { code: '2', label: 'Within 50m of crossing' },
    { code: '3', label: 'Not at crossing' },
  ];
  readonly movements: CodeOption[] = [
    { code: '1', label: 'Facing traffic' }, { code: '2', label: 'Back to traffic' }, { code: '3', label: 'Crossing road' },
  ];
  readonly actions: CodeOption[] = [
    { code: '1', label: 'Walking' }, { code: '2', label: 'Running' }, { code: '3', label: 'Standing' },
    { code: '4', label: 'Playing' }, { code: '5', label: 'Sitting' }, { code: '6', label: 'Lying down' },
    { code: '7', label: 'Working' }, { code: '98', label: 'Other' },
  ];
  readonly clothingColours: CodeOption[] = [
    { code: '1', label: 'Light' }, { code: '2', label: 'Dark' }, { code: '3', label: 'Light & Dark' },
    { code: '4', label: 'Reflective' }, { code: '98', label: 'Other' },
  ];
  readonly pedestrianManoeuvres: CodeOption[] = [
    { code: '1', label: 'Crossing on pedestrian crossing' }, { code: '2', label: 'Crossing not on pedestrian crossing' },
    { code: '3', label: 'Walking on carriageway' }, { code: '4', label: 'Standing on carriageway' },
    { code: '98', label: 'Other' }, { code: '99', label: 'Unknown' },
  ];

  constructor() {
    effect(() => {
      const existing = this.store.report()?.persons?.filter(p => p.role === 'Pedestrian' || p.role === 'Bicyclist');
      if (!existing) return;
      untracked(() => {
        // Unsaved typing wins over a reload (e.g. the reload after an upload): never overwrite it.
        if (this.store.dirtySections().includes('E')) return;
        this.persons.set(existing.map((p: any) => {
          const d = p.pedestrianDetails ?? {};
          const [home1, home2] = splitLines(p.residentialAddress);
          const [amb1, amb2] = splitLines(p.ambulanceAndHospital);
          return {
            role: p.role,
            partyCode: p.partyCode ?? 'P',
            idType: p.idType ?? 'SA ID',
            idNumber: p.idNumber ?? '',
            age: p.age != null ? String(p.age) : '',
            idCountry: p.countryOfOrigin ?? '',
            surname: p.surname ?? '',
            initials: p.initials ?? '',
            fullNames: p.fullNames ?? '',
            homeAddressLine1: home1,
            homeAddressLine2: home2,
            cellPhone: p.cellPhone ?? '',
            otherPhone: p.otherPhone ?? '',
            otherPhoneType: p.otherPhoneType ?? '',
            populationGroupCode: p.populationGroupCode ?? '',
            genderCode: p.genderCode ?? '',
            injurySeverityCode: p.injurySeverityCode ?? '3',
            ambulanceLine1: amb1,
            ambulanceLine2: amb2,
            helmetCode: p.seatbeltHelmetCode ?? '',
            liquorDrugSuspectedCode: p.alcoholSuspectedCode ?? '',
            liquorDrugTestedCode: p.alcoholTestCode ?? '',
            positionCode: d.positionCode ?? '1',
            locationCode: d.locationCode ?? '1',
            movementCode: d.manoeuvreCode ?? '',
            actionCode: d.actionCode ?? '1',
            actionOther: d.actionOther ?? '',
            clothingColourCode: d.clothingColourCode ?? '1',
            clothingOther: d.clothingOther ?? '',
            pedestrianManoeuvreCode: d.pedestrianManoeuvreCode ?? '1',
          } satisfies PedestrianFormModel;
        }));
      });
    });
  }

  addPerson(role: PedestrianRole): void {
    this.persons.update(list => [...list, this.emptyPerson(role, this.nextPartyCode(list))]);
    this.store.markDirty('E');
  }

  async removePerson(idx: number): Promise<void> {
    const p = this.persons()[idx];
    if (!p) return;
    const ok = await this.dialog.confirmDanger({
      title: `Remove ${p.role.toLowerCase()} ${p.partyCode}?`,
      text: p.surname ? `${p.surname} and everything captured for them will be removed from this report.` : 'Everything captured for this person will be removed from this report.',
      confirmText: `Remove ${p.role.toLowerCase()}`,
    });
    if (!ok) return;
    this.persons.update(list => list.filter((_, i) => i !== idx));
    this.store.markDirty('E');
  }

  updateField<K extends keyof PedestrianFormModel>(idx: number, key: K, val: PedestrianFormModel[K]): void {
    this.persons.update(list => list.map((p, i) => {
      if (i !== idx) return p;
      const next = { ...p, [key]: val };
      // Clear "Specify" text when its option is no longer selected; helmet only applies to bicyclists
      if (key === 'actionCode' && val !== '98') next.actionOther = '';
      if (key === 'clothingColourCode' && val !== '98') next.clothingOther = '';
      if (key === 'role' && val === 'Pedestrian') next.helmetCode = '';
      return next;
    }));
    this.store.markDirty('E');
  }

  async save(): Promise<void> {
    const issues = validatePersons(
      this.persons().map(p => ({ partyCode: p.partyCode, idType: p.idType, idNumber: p.idNumber ?? '', age: p.age ?? '' })),
      p => `Pedestrian ${p.partyCode}`);
    this.store.setIssues('E', issues);
    if (issues.length) return;
    await this.store.saveSection('E', {
      persons: this.persons().map(p => ({
        role: p.role,
        partyCode: p.partyCode,
        idType: p.idType || 'SA ID',
        idNumber: p.idNumber || null,
        age: toInt(p.age),
        countryOfOrigin: p.idCountry || null,
        surname: p.surname || null,
        initials: p.initials || null,
        fullNames: p.fullNames || null,
        residentialAddress: joinLines(p.homeAddressLine1, p.homeAddressLine2),
        cellPhone: p.cellPhone || null,
        otherPhone: p.otherPhone || null,
        otherPhoneType: p.otherPhoneType || null,
        populationGroupCode: p.populationGroupCode || null,
        genderCode: p.genderCode || null,
        injurySeverityCode: p.injurySeverityCode,
        ambulanceAndHospital: joinLines(p.ambulanceLine1, p.ambulanceLine2),
        seatbeltHelmetCode: p.role === 'Bicyclist' ? p.helmetCode || null : null,
        // The CR1 asks one "Liquor / drug" question here; the API keeps it in the alcohol fields (as mobile does).
        alcoholSuspectedCode: p.liquorDrugSuspectedCode || null,
        alcoholTestCode: p.liquorDrugTestedCode || null,
        driverLicence: null,
        pedestrianDetails: {
          positionCode: p.positionCode,
          locationCode: p.locationCode,
          manoeuvreCode: p.movementCode || null,
          actionCode: p.actionCode,
          actionOther: p.actionOther || null,
          clothingColourCode: p.clothingColourCode,
          clothingOther: p.clothingOther || null,
          pedestrianManoeuvreCode: p.pedestrianManoeuvreCode,
        },
      })),
    });
  }

  /** P, Q, R … — next letter after the highest one in use, so removing someone never creates duplicates. */
  private nextPartyCode(list: PedestrianFormModel[]): string {
    const highest = list
      .map(p => p.partyCode.toUpperCase().charCodeAt(0))
      .filter(c => c >= 80 && c <= 90)
      .reduce((max, c) => Math.max(max, c), 79);
    return String.fromCharCode(Math.min(highest + 1, 90));
  }

  private emptyPerson(role: PedestrianRole, partyCode: string): PedestrianFormModel {
    return {
      role, partyCode,
      idType: 'SA ID', idNumber: '', age: '', idCountry: '', surname: '', initials: '', fullNames: '',
      homeAddressLine1: '', homeAddressLine2: '', cellPhone: '', otherPhone: '', otherPhoneType: '',
      populationGroupCode: '', genderCode: '', injurySeverityCode: '3',
      ambulanceLine1: '', ambulanceLine2: '', helmetCode: '',
      liquorDrugSuspectedCode: '', liquorDrugTestedCode: '',
      positionCode: '1', locationCode: '1', movementCode: '', actionCode: '1', actionOther: '',
      clothingColourCode: '1', clothingOther: '', pedestrianManoeuvreCode: '1',
    };
  }
}
