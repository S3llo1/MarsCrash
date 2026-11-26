import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { LookupService } from '@core/api/lookup.service';
import { CrashReportStore } from '@features/crash-reports/data-access/crash-report.store';
import { CodeOption } from '../cr1-options';
import { FormIssue, validatePersons, validateSectionA, validateSectionB, validateSectionF, validateSectionG } from '@core/validation/cr1-validators';

export interface VehicleFormModel {
  vehicleLetter: string;
  vehicleTypeCode: string;
  registrationCountryCode: string;
  licenceAndDiscNumber: string;
  colourAndMake: string;
  model: string;
  vinNumber: string;
  specialFunctionCode: string;
  positionBeforeCrashCode: string;
  manoeuvreCode: string;
  damageZoneCodes: string[];
  dangerousGoodsCarried: boolean;
  unNumber: string;
}

const NO_DAMAGE = '19';

@Injectable()
export class SectionBVehiclesFacade {
  readonly store = inject(CrashReportStore);
  private readonly lookup = inject(LookupService);

  readonly vehicles = signal<VehicleFormModel[]>([this.emptyVehicle('A')]);
  readonly activeIndex = signal(0);
  readonly vehicleTypes = computed(() => this.lookup.lookups()?.categories['VehicleType'] ?? []);

  // ── CR1 option lists (codes exactly as printed) ──
  readonly registrationCountries: CodeOption[] = [
    { code: '1', label: 'RSA' }, { code: '2', label: 'Other' },
  ];

  readonly specialFunctions: CodeOption[] = [
    { code: '1', label: 'None' }, { code: '2', label: 'Taxi' }, { code: '3', label: 'Bus' },
    { code: '4', label: 'Police' }, { code: '5', label: 'Military' }, { code: '6', label: 'EMS' },
    { code: '99', label: 'Unknown' }, { code: '98', label: 'Other' },
  ];

  readonly manoeuvres: CodeOption[] = [
    { code: '1', label: 'Turning right' }, { code: '2', label: 'Turning left' },
    { code: '3', label: 'U-turn' }, { code: '4', label: 'Enter traffic flow' },
    { code: '5', label: 'Merging' }, { code: '6', label: 'Diverging' },
    { code: '7', label: 'Overtaking: pass to right' }, { code: '8', label: 'Overtaking: pass to left' },
    { code: '9', label: 'Travelling straight' }, { code: '10', label: 'Reversing' },
    { code: '11', label: 'Sudden start' }, { code: '12', label: 'Sudden stop' },
    { code: '13', label: 'Busy parking' }, { code: '14', label: 'Changing lane' },
    { code: '15', label: 'Swerving' }, { code: '16', label: 'Slowing down' },
    { code: '17', label: 'Avoiding object' }, { code: '18', label: 'Stationary' },
    { code: '19', label: 'Parking / parked' }, { code: '99', label: 'Other' },
  ];

  readonly positions: CodeOption[] = [
    { code: '1', label: 'Correct road lane' }, { code: '2', label: 'Wrong road lane' },
    { code: '3', label: 'Wrong side of road' }, { code: '4', label: 'Road shoulder' },
    { code: '5', label: 'On-road parking bay' }, { code: '6', label: 'Off-road parking bay' },
  ];

  readonly damageZones: CodeOption[] = [
    { code: '1', label: 'Right front' }, { code: '2', label: 'Right mid-front' },
    { code: '3', label: 'Right mid-back' }, { code: '4', label: 'Back right' },
    { code: '5', label: 'Back centre' }, { code: '6', label: 'Back left' },
    { code: '7', label: 'Left mid-back' }, { code: '8', label: 'Left mid-front' },
    { code: '9', label: 'Left front' }, { code: '10', label: 'Front centre' },
    { code: '11', label: 'Bonnet' }, { code: '12', label: 'Roof' },
    { code: '13', label: 'Boot' }, { code: '14', label: 'Multiple' },
    { code: '15', label: 'Caught fire' }, { code: '16', label: 'Rolled' },
    { code: '17', label: 'Damage undercarriage' }, { code: '18', label: 'Damage no detail' },
    { code: '19', label: 'No damage' }, { code: '20', label: 'Windscreen / windows' },
    { code: '21', label: 'Wheel / Rim' },
  ];

  readonly currentVehicle = computed(() => this.vehicles()[this.activeIndex()] ?? this.vehicles()[0]);

  constructor() {
    effect(() => {
      const existing = this.store.report()?.vehicles;
      if (!existing || existing.length === 0) return;
      untracked(() => {
        // Unsaved typing wins over a reload (e.g. the reload after an upload): never overwrite it.
        if (this.store.dirtySections().includes('B')) return;
        this.vehicles.set(existing.map(v => ({
          vehicleLetter: v.vehicleLetter,
          vehicleTypeCode: v.vehicleTypeCode ?? '01',
          registrationCountryCode: v.registrationCountryCode ?? '1',
          licenceAndDiscNumber: v.licenceAndDiscNumber ?? '',
          colourAndMake: v.colourAndMake ?? '',
          model: v.model ?? '',
          vinNumber: v.vinNumber ?? '',
          specialFunctionCode: v.specialFunctionCode ?? '1',
          positionBeforeCrashCode: v.positionBeforeCrashCode ?? '1',
          manoeuvreCode: v.manoeuvreCode ?? '9',
          damageZoneCodes: (v.damageZones ?? []).map((z: any) => z.damageZoneCode),
          dangerousGoodsCarried: v.dangerousGoods?.dangerousGoodsCarriedCode === '1',
          unNumber: v.dangerousGoods?.unNumber ?? '',
        })));
      });
    });
  }

  selectVehicle(idx: number): void {
    this.activeIndex.set(idx);
  }

  addVehicle(): void {
    const nextLetter = String.fromCharCode(65 + this.vehicles().length);
    this.vehicles.update(list => [...list, this.emptyVehicle(nextLetter)]);
    this.activeIndex.set(this.vehicles().length - 1);
    this.store.markDirty('B');
  }

  updateField<K extends keyof VehicleFormModel>(key: K, value: VehicleFormModel[K]): void {
    const idx = this.activeIndex();
    this.vehicles.update(list => list.map((v, i) => (i === idx ? { ...v, [key]: value } : v)));
    this.store.markDirty('B');
  }

  hasDamage(code: string): boolean {
    return this.currentVehicle().damageZoneCodes.includes(code);
  }

  /** "19 No damage" is exclusive: selecting it clears the rest, selecting anything else clears it. */
  toggleDamageZone(code: string): void {
    const current = this.currentVehicle().damageZoneCodes;
    let updated: string[];
    if (current.includes(code)) {
      updated = current.filter(c => c !== code);
    } else if (code === NO_DAMAGE) {
      updated = [NO_DAMAGE];
    } else {
      updated = [...current.filter(c => c !== NO_DAMAGE), code];
    }
    this.updateField('damageZoneCodes', updated);
  }

  async save(): Promise<void> {
    const issues = validateSectionB(this.vehicles().map(v => ({ vehicleLetter: v.vehicleLetter, vinNumber: v.vinNumber ?? '' })));
    this.store.setIssues('B', issues);
    if (issues.length) return;
    await this.store.saveSection('B', {
      vehicles: this.vehicles().map(v => ({
        vehicleLetter: v.vehicleLetter,
        vehicleTypeCode: v.vehicleTypeCode,
        registrationCountryCode: v.registrationCountryCode,
        licenceAndDiscNumber: v.licenceAndDiscNumber || null,
        colourAndMake: v.colourAndMake || null,
        model: v.model || null,
        vinNumber: v.vinNumber || null,
        specialFunctionCode: v.specialFunctionCode,
        positionBeforeCrashCode: v.positionBeforeCrashCode,
        manoeuvreCode: v.manoeuvreCode,
        damageZoneCodes: v.damageZoneCodes,
        dangerousGoods: v.dangerousGoodsCarried
          ? { dangerousGoodsCarriedCode: '1', unNumber: v.unNumber || null }
          : { dangerousGoodsCarriedCode: '2' },
      })),
    });
  }

  private emptyVehicle(letter: string): VehicleFormModel {
    return {
      vehicleLetter: letter, vehicleTypeCode: '01', registrationCountryCode: '1',
      licenceAndDiscNumber: '', colourAndMake: '', model: '', vinNumber: '',
      specialFunctionCode: '1', positionBeforeCrashCode: '1', manoeuvreCode: '9',
      damageZoneCodes: [], dangerousGoodsCarried: false, unNumber: '',
    };
  }
}