import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { LookupService } from '../../../../../core/services/lookup.service';
import { DialogService } from '../../../../../core/ui/dialog.service';
import { CrashReportStore } from '../../../store/crash-report.store';

export type PersonRole = 'Driver' | 'Passenger';

export interface PersonFormModel {
  role: PersonRole;
  partyCode: string;
  vehicleLetter: string;

  // Identity
  idType: string;
  idNumber: string;
  age: string;
  idCountry: string;
  nationality: string;
  surname: string;
  initials: string;
  fullNames: string;

  // Contact
  homeAddressLine1: string;
  homeAddressLine2: string;
  cellPhone: string;
  otherPhone: string;
  otherPhoneType: string; // H | W
  workAddressLine1: string;
  workAddressLine2: string;

  // Demographics
  populationGroupCode: string;
  genderCode: string;

  // Driver only
  licenceTypeCode: string; // 1 DL | 2 LL | 9 None
  licenceNumber: string;
  licenceIssueDay: string;
  licenceIssueMonth: string;
  licenceIssueYear: string;
  licenceCode: string;
  licenceCodeOther: string;
  prdpCode: string;
  prdpExpiryDay: string;
  prdpExpiryMonth: string;
  prdpExpiryYear: string;
  alcoholSuspectedCode: string;
  alcoholTestCode: string;
  drugSuspectedCode: string;
  drugTestCode: string;
  anyPassengersOrPedestrians: boolean | null;

  // Passenger only
  seatingPositionCode: string;
  childRestraintCode: string;
  liquorDrugSuspectedCode: string;
  liquorDrugTestedCode: string;

  // Both
  injurySeverityCode: string;
  ambulanceLine1: string;
  ambulanceLine2: string;
  seatbeltHelmetCode: string;
}

export interface CodeOption {
  code: string;
  label: string;
}

const LICENCE_TYPE_TO_API: Record<string, string> = { '1': 'Dl', '2': 'Ll', '9': 'None' };
const LICENCE_TYPE_FROM_API: Record<string, string> = { dl: '1', ll: '2', none: '9' };

@Injectable()
export class SectionCPersonsFacade {
  readonly store = inject(CrashReportStore);
  private readonly lookup = inject(LookupService);
  private readonly dialog = inject(DialogService);

  readonly persons = signal<PersonFormModel[]>([this.emptyPerson('Driver', 'A', 'A')]);
  readonly severityOptions = computed<CodeOption[]>(() => this.lookup.lookups()?.categories['InjurySeverity'] ?? []);
  readonly licenceCodes = computed<CodeOption[]>(() => this.lookup.lookups()?.categories['LicenceCode'] ?? []);

  /** Persons of a role, paired two per row exactly like the printed form (left / right of the label column). */
  readonly driverPairs = computed(() => this.pairsFor('Driver'));
  readonly passengerPairs = computed(() => this.pairsFor('Passenger'));

  // ── CR1 option lists (codes as printed on pages 1 & 3) ──
  readonly idTypes = ['SA ID', 'Passport', 'Other'];
  readonly populationGroups: CodeOption[] = [
    { code: '1', label: 'Black African' }, { code: '2', label: 'Coloured' }, { code: '3', label: 'Indian / Asian' },
    { code: '4', label: 'White' }, { code: '98', label: 'Other' }, { code: '99', label: 'Unknown' },
  ];
  readonly genders: CodeOption[] = [
    { code: '1', label: 'Male' }, { code: '2', label: 'Female' }, { code: '99', label: 'Unknown' },
  ];
  readonly licenceTypes: CodeOption[] = [
    { code: '1', label: 'DL' }, { code: '2', label: 'LL' }, { code: '9', label: 'None' },
  ];
  readonly prdpCodes: CodeOption[] = [
    { code: '1', label: 'Passengers' }, { code: '2', label: 'Goods' }, { code: '3', label: 'Dangerous Goods' },
  ];
  readonly seatbeltHelmet: CodeOption[] = [
    { code: '1', label: 'SB available used' }, { code: '2', label: 'SB available not used' },
    { code: '3', label: 'H used' }, { code: '4', label: 'H not used' }, { code: '99', label: 'Unknown' },
  ];
  readonly yesNoUnknown: CodeOption[] = [
    { code: '1', label: 'Yes' }, { code: '2', label: 'No' }, { code: '99', label: 'Unknown' },
  ];
  readonly yesNo: CodeOption[] = [
    { code: '1', label: 'Yes' }, { code: '2', label: 'No' },
  ];
  readonly testOutcomes: CodeOption[] = [
    { code: '1', label: 'Test given' }, { code: '2', label: 'Test not given' }, { code: '3', label: 'Test refused' },
  ];
  readonly seatingPositions: CodeOption[] = [
    { code: '1', label: 'Front' }, { code: '2', label: 'Rear' }, { code: '98', label: 'Other' }, { code: '99', label: 'Unknown' },
  ];
  readonly childRestraint: CodeOption[] = [
    { code: '1', label: 'Yes' }, { code: '2', label: 'No' }, { code: '3', label: 'Available not used' }, { code: '99', label: 'Unknown' },
  ];

  constructor() {
    effect(() => {
      const existing = this.store.report()?.persons?.filter(p => p.role === 'Driver' || p.role === 'Passenger');
      if (!existing || existing.length === 0) return;
      const vehById = new Map((this.store.report()?.vehicles ?? []).map(v => [v.id, v.vehicleLetter]));

      untracked(() => {
        this.persons.set(existing.map((p: any) => {
          const lic = p.driverLicence;
          const [liY, liM, liD] = splitDate(lic?.dateOfIssue);
          const [prY, prM, prD] = splitDate(p.prdpExpiryDate);
          return {
            role: p.role,
            partyCode: p.partyCode ?? 'A',
            vehicleLetter: vehById.get(p.crashVehicleId) ?? 'A',
            idType: p.idType ?? 'SA ID',
            idNumber: p.idNumber ?? '',
            age: p.age != null ? String(p.age) : '',
            idCountry: p.idCountry ?? '',
            nationality: p.nationality ?? '',
            surname: p.surname ?? '',
            initials: p.initials ?? '',
            fullNames: p.fullNames ?? '',
            homeAddressLine1: p.homeAddressLine1 ?? '',
            homeAddressLine2: p.homeAddressLine2 ?? '',
            cellPhone: p.cellPhone ?? '',
            otherPhone: p.otherPhone ?? '',
            otherPhoneType: p.otherPhoneType ?? '',
            workAddressLine1: p.workAddressLine1 ?? '',
            workAddressLine2: p.workAddressLine2 ?? '',
            populationGroupCode: p.populationGroupCode ?? '',
            genderCode: p.genderCode ?? '',
            licenceTypeCode: LICENCE_TYPE_FROM_API[String(lic?.licenceType ?? '').toLowerCase()] ?? (p.role === 'Driver' ? '1' : ''),
            licenceNumber: lic?.licenceNumber ?? '',
            licenceIssueDay: liD, licenceIssueMonth: liM, licenceIssueYear: liY,
            licenceCode: lic?.licenceCode ?? 'B',
            licenceCodeOther: lic?.licenceCodeOther ?? '',
            prdpCode: p.prdpCode ?? '',
            prdpExpiryDay: prD, prdpExpiryMonth: prM, prdpExpiryYear: prY,
            alcoholSuspectedCode: p.alcoholSuspectedCode ?? '',
            alcoholTestCode: p.alcoholTestCode ?? '',
            drugSuspectedCode: p.drugSuspectedCode ?? '',
            drugTestCode: p.drugTestCode ?? '',
            anyPassengersOrPedestrians: p.anyPassengersOrPedestrians ?? null,
            seatingPositionCode: p.seatingPositionCode ?? '',
            childRestraintCode: p.childRestraintCode ?? '',
            liquorDrugSuspectedCode: p.liquorDrugSuspectedCode ?? '',
            liquorDrugTestedCode: p.liquorDrugTestedCode ?? '',
            injurySeverityCode: p.injurySeverityCode ?? '4',
            ambulanceLine1: p.ambulanceLine1 ?? '',
            ambulanceLine2: p.ambulanceLine2 ?? '',
            seatbeltHelmetCode: p.seatbeltHelmetCode ?? '1',
          } satisfies PersonFormModel;
        }));
      });
    });
  }

  addPerson(role: PersonRole): void {
    const count = this.persons().filter(p => p.role === role).length;
    const code = role === 'Driver' ? String.fromCharCode(65 + count) : String(count + 1);
    const defaultVeh = role === 'Driver'
      ? code
      : this.store.savedVehicles()[0]?.vehicleLetter ?? 'A';
    this.persons.update(list => [...list, this.emptyPerson(role, code, defaultVeh)]);
    this.store.markDirty('C');
  }

  async removePerson(idx: number): Promise<void> {
    const p = this.persons()[idx];
    if (!p) return;
    const name = [p.surname, p.fullNames].filter(Boolean).join(', ');
    const ok = await this.dialog.confirmDanger({
      title: `Remove ${p.role.toLowerCase()} ${p.partyCode}?`,
      text: name ? `${name} and everything captured for them will be removed from this report.` : 'Everything captured for this person will be removed from this report.',
      confirmText: `Remove ${p.role.toLowerCase()}`,
    });
    if (!ok) return;
    this.persons.update(list => list.filter((_, i) => i !== idx));
    this.store.markDirty('C');
  }

  updateField<K extends keyof PersonFormModel>(idx: number, key: K, value: PersonFormModel[K]): void {
    this.persons.update(list => list.map((p, i) => (i === idx ? { ...p, [key]: value } : p)));
    this.store.markDirty('C');
  }

  async save(): Promise<void> {
    await this.store.saveSection('C', {
      persons: this.persons().map(p => {
        const isDriver = p.role === 'Driver';
        return {
          role: p.role,
          partyCode: p.partyCode,
          vehicleLetter: p.vehicleLetter,
          idType: p.idType || 'SA ID',
          idNumber: p.idNumber || null,
          age: toInt(p.age),
          idCountry: p.idCountry || null,
          nationality: isDriver ? p.nationality || null : null,
          surname: p.surname || null,
          initials: p.initials || null,
          fullNames: p.fullNames || null,
          homeAddressLine1: p.homeAddressLine1 || null,
          homeAddressLine2: p.homeAddressLine2 || null,
          cellPhone: p.cellPhone || null,
          otherPhone: p.otherPhone || null,
          otherPhoneType: p.otherPhoneType || null,
          workAddressLine1: isDriver ? p.workAddressLine1 || null : null,
          workAddressLine2: isDriver ? p.workAddressLine2 || null : null,
          populationGroupCode: p.populationGroupCode || null,
          genderCode: p.genderCode || null,
          injurySeverityCode: p.injurySeverityCode,
          ambulanceLine1: p.ambulanceLine1 || null,
          ambulanceLine2: p.ambulanceLine2 || null,
          seatbeltHelmetCode: p.seatbeltHelmetCode,

          // Driver block (page 1)
          prdpCode: isDriver ? p.prdpCode || null : null,
          prdpExpiryDate: isDriver ? joinDate(p.prdpExpiryYear, p.prdpExpiryMonth, p.prdpExpiryDay) : null,
          alcoholSuspectedCode: isDriver ? p.alcoholSuspectedCode || null : null,
          alcoholTestCode: isDriver ? p.alcoholTestCode || null : null,
          drugSuspectedCode: isDriver ? p.drugSuspectedCode || null : null,
          drugTestCode: isDriver ? p.drugTestCode || null : null,
          anyPassengersOrPedestrians: isDriver ? p.anyPassengersOrPedestrians : null,
          driverLicence: isDriver
            ? {
                licenceType: LICENCE_TYPE_TO_API[p.licenceTypeCode] ?? 'Dl',
                licenceCode: p.licenceCode,
                licenceCodeOther: p.licenceCodeOther || null,
                licenceNumber: p.licenceNumber || null,
                dateOfIssue: joinDate(p.licenceIssueYear, p.licenceIssueMonth, p.licenceIssueDay),
              }
            : null,

          // Passenger block (page 3)
          seatingPositionCode: isDriver ? null : p.seatingPositionCode || null,
          childRestraintCode: isDriver ? null : p.childRestraintCode || null,
          liquorDrugSuspectedCode: isDriver ? null : p.liquorDrugSuspectedCode || null,
          liquorDrugTestedCode: isDriver ? null : p.liquorDrugTestedCode || null,
        };
      }),
    });
  }

  private pairsFor(role: PersonRole): number[][] {
    const idxs = this.persons()
      .map((p, i) => (p.role === role ? i : -1))
      .filter(i => i >= 0);
    const pairs: number[][] = [];
    for (let i = 0; i < idxs.length; i += 2) pairs.push(idxs.slice(i, i + 2));
    return pairs;
  }

  private emptyPerson(role: PersonRole, partyCode: string, vehicleLetter: string): PersonFormModel {
    return {
      role, partyCode, vehicleLetter,
      idType: 'SA ID', idNumber: '', age: '', idCountry: '', nationality: '',
      surname: '', initials: '', fullNames: '',
      homeAddressLine1: '', homeAddressLine2: '', cellPhone: '', otherPhone: '', otherPhoneType: '',
      workAddressLine1: '', workAddressLine2: '',
      populationGroupCode: '', genderCode: '',
      licenceTypeCode: role === 'Driver' ? '1' : '', licenceNumber: '',
      licenceIssueDay: '', licenceIssueMonth: '', licenceIssueYear: '',
      licenceCode: 'B', licenceCodeOther: '',
      prdpCode: '', prdpExpiryDay: '', prdpExpiryMonth: '', prdpExpiryYear: '',
      alcoholSuspectedCode: '', alcoholTestCode: '', drugSuspectedCode: '', drugTestCode: '',
      anyPassengersOrPedestrians: null,
      seatingPositionCode: '', childRestraintCode: '', liquorDrugSuspectedCode: '', liquorDrugTestedCode: '',
      injurySeverityCode: '4', ambulanceLine1: '', ambulanceLine2: '', seatbeltHelmetCode: '1',
    };
  }
}

function splitDate(iso: string | null | undefined): [string, string, string] {
  const [y = '', m = '', d = ''] = String(iso ?? '').slice(0, 10).split('-');
  return [y, m, d];
}

function joinDate(y: string, m: string, d: string): string | null {
  if (!y || !m || !d) return null;
  return `${y.padStart(4, '20')}-${m.padStart(2, '0')}-${d.padStart(2, '0')}`;
}

function toInt(value: string): number | null {
  const n = parseInt(value, 10);
  return Number.isFinite(n) ? n : null;
}