import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { LookupService } from '@core/api/lookup.service';
import { CrashReportStore } from '@features/crash-reports/data-access/crash-report.store';
import { toInt } from '../form-values';
import { FormIssue, validatePersons, validateSectionA, validateSectionB, validateSectionF, validateSectionG } from '@core/validation/cr1-validators';

@Injectable()
export class SectionALocationFacade {
  readonly store = inject(CrashReportStore);
  private readonly lookup = inject(LookupService);

  readonly provinces = computed(() => this.lookup.lookups()?.provinces ?? []);
  readonly selectedProvinceId = signal<number>(3);
  readonly capturingNumber = computed(() => this.store.report()?.location?.capturingNumber ?? '');

  // Row 1-4 Header Blocks (exact CR1 Page 1)
  readonly sapsArea = signal('');
  readonly formOfCurrent = signal('1');
  readonly formOfTotal = signal('1');
  readonly casPart1 = signal('');
  readonly casPart2 = signal('');
  readonly casPart3 = signal('');
  readonly crNumber = signal('');
  readonly noOfAppendices = signal('0');

  readonly incidentReportNumber = signal('');
  readonly crashDay = signal(new Date().toISOString().slice(8, 10));
  readonly crashMonth = signal(new Date().toISOString().slice(5, 7));
  readonly crashYear = signal(new Date().toISOString().slice(0, 4));
  readonly crashHour = signal('12');
  readonly crashMinute = signal('00');
  readonly numberOfVehiclesInvolved = signal('2');

  // CRASH LOCATION Bar
  readonly isBuiltUpArea = signal<boolean | null>(true);
  readonly speedLimitKmh = signal('');
  readonly roadNumber = signal('');
  readonly kmMarkerNumber = signal('');

  // TOWN / CITY (Left) vs FREEWAY / RURAL (Right)
  readonly streetOrRoadName = signal('');
  readonly gpsX = signal('');
  readonly gpsY = signal('');
  readonly townAtIntersection = signal('');
  readonly townOrBetween = signal('');
  readonly suburb = signal('');
  readonly cityOrTown = signal('');
  readonly betweenTowns = signal('');

  readonly ruralAtIntersection = signal('');
  readonly ruralApproxKm = signal('');
  readonly compassDirection = signal(''); // N | S | E | W
  readonly ruralFrom = signal('');
  readonly ruralMarkerRoadSection = signal('');
  readonly ruralMarkerKm = signal('');
  readonly ruralNextCityTown = signal('');

  constructor() {
    effect(() => {
      const report = this.store.report();
      if (!report) return;
      untracked(() => {
        // Unsaved typing wins over a reload (e.g. the reload after an upload): never overwrite it.
        if (this.store.dirtySections().includes('A')) return;
        this.selectedProvinceId.set(report.provinceId ?? 3);

        const loc = report.location;
        if (!loc) return;

        this.sapsArea.set(loc.sapsArea ?? '');
        this.formOfCurrent.set(String(loc.formOfCurrent ?? 1));
        this.formOfTotal.set(String(loc.formOfTotal ?? 1));
        this.noOfAppendices.set(String(loc.noOfAppendices ?? 0));

        const casParts = String(loc.casNumber ?? '').split('/');
        this.casPart1.set(casParts[0] ?? '');
        this.casPart2.set(casParts[1] ?? '');
        this.casPart3.set(casParts[2] ?? '');
        this.crNumber.set(loc.crNumber ?? '');
        this.incidentReportNumber.set(loc.incidentReportNumber ?? '');

        if (loc.crashDate) {
          const [y, m, d] = String(loc.crashDate).split('-');
          if (y && m && d) { this.crashYear.set(y); this.crashMonth.set(m); this.crashDay.set(d.slice(0, 2)); }
        }
        if (loc.crashTime) {
          const [hh, mm] = String(loc.crashTime).split(':');
          if (hh && mm) { this.crashHour.set(hh); this.crashMinute.set(mm); }
        }

        this.numberOfVehiclesInvolved.set(String(loc.numberOfVehiclesInvolved ?? 2));
        this.isBuiltUpArea.set(loc.isBuiltUpArea ?? true);
        this.speedLimitKmh.set(loc.speedLimitKmh ? String(loc.speedLimitKmh) : '');
        this.roadNumber.set(loc.roadNumber ?? '');
        this.kmMarkerNumber.set(loc.kmMarkerNumber ?? '');
        this.streetOrRoadName.set(loc.streetOrRoadName ?? '');
        this.gpsX.set(loc.gpsX ? String(loc.gpsX) : '');
        this.gpsY.set(loc.gpsY ? String(loc.gpsY) : '');

        // Town / city — individual fields; fall back to the legacy composites (first segment only)
        this.townAtIntersection.set(loc.townAtIntersection ?? firstSegment(loc.intersectionWith));
        this.townOrBetween.set(loc.townOrBetween ?? '');
        this.suburb.set(loc.suburb ?? '');
        this.cityOrTown.set(loc.cityOrTown ?? '');
        this.betweenTowns.set(loc.betweenTowns ?? '');

        // Freeway / rural
        this.ruralAtIntersection.set(loc.ruralAtIntersection ?? '');
        this.ruralApproxKm.set(loc.ruralApproxKm != null ? String(loc.ruralApproxKm) : '');
        this.compassDirection.set(loc.compassDirection ?? '');
        this.ruralFrom.set(loc.ruralFromPoint ?? firstSegment(loc.ruralFromDescription));
        this.ruralMarkerRoadSection.set(loc.ruralMarkerRoadSection ?? '');
        this.ruralMarkerKm.set(loc.ruralMarkerKm ?? '');
        this.ruralNextCityTown.set(loc.ruralNextCityTown ?? '');
      });
    });
  }

  touch(): void {
    this.store.markDirty('A');
  }

  selectProvince(id: number): void {
    this.selectedProvinceId.set(id);
    this.touch();
  }

  toggleCompass(dir: string): void {
    this.compassDirection.set(this.compassDirection() === dir ? '' : dir);
    this.touch();
  }

  /** CR1 checks before saving; problems are listed above the Save button. */
  private passesChecks(): boolean {
    const issues: FormIssue[] = validateSectionA({
      crashDay: this.crashDay(), crashMonth: this.crashMonth(), crashYear: this.crashYear(),
      crashHour: this.crashHour(), crashMinute: this.crashMinute(),
      gpsX: String(this.gpsX() ?? ''), gpsY: String(this.gpsY() ?? ''),
      speedLimitKmh: String(this.speedLimitKmh() ?? ''), numberOfVehiclesInvolved: String(this.numberOfVehiclesInvolved() ?? ''),
      formOfCurrent: String(this.formOfCurrent() ?? ''), formOfTotal: String(this.formOfTotal() ?? ''),
    });
    this.store.setIssues('A', issues);
    return issues.length === 0;
  }

  async save(): Promise<void> {
    if (!this.passesChecks()) return;
    const cas = [this.casPart1(), this.casPart2(), this.casPart3()].filter(Boolean).join('/');
    const isoDate = `${this.crashYear().padStart(4, '20')}-${this.crashMonth().padStart(2, '0')}-${this.crashDay().padStart(2, '0')}`;
    const isoTime = `${this.crashHour().padStart(2, '0')}:${this.crashMinute().padStart(2, '0')}:00`;

    // Legacy composites — kept so existing API consumers / reports keep working
    const ruralComposite = [
      this.ruralFrom(),
      this.ruralApproxKm() ? `${this.ruralApproxKm()}km ${this.compassDirection()}` : '',
      this.ruralNextCityTown() ? `AND ${this.ruralNextCityTown()}` : '',
    ].filter(Boolean).join(' | ');

    const intersectionComposite = [
      this.townAtIntersection() || this.ruralAtIntersection(),
      this.townOrBetween() ? `BETW ${this.townOrBetween()}` : '',
    ].filter(Boolean).join(' | ');

    await this.store.saveSection('A', {
      provinceId: this.selectedProvinceId(),
      sapsArea: this.sapsArea() || null,
      formOfCurrent: toInt(this.formOfCurrent()) ?? 1,
      formOfTotal: toInt(this.formOfTotal()) ?? 1,
      noOfAppendices: toInt(this.noOfAppendices()) ?? 0,
      casNumber: cas || null,
      crNumber: this.crNumber() || null,
      incidentReportNumber: this.incidentReportNumber() || null,
      crashDate: isoDate,
      crashTime: isoTime,
      numberOfVehiclesInvolved: Number(this.numberOfVehiclesInvolved()) || 1,
      isBuiltUpArea: this.isBuiltUpArea() ?? true,
      speedLimitKmh: this.speedLimitKmh() ? Number(this.speedLimitKmh()) : null,
      roadNumber: this.roadNumber() || null,
      kmMarkerNumber: this.kmMarkerNumber() || this.ruralMarkerKm() || null,
      streetOrRoadName: this.streetOrRoadName() || null,
      gpsX: this.gpsX() ? Number(this.gpsX()) : null,
      gpsY: this.gpsY() ? Number(this.gpsY()) : null,

      // Town / city (individual)
      townAtIntersection: this.townAtIntersection() || null,
      townOrBetween: this.townOrBetween() || null,
      suburb: this.suburb() || null,
      cityOrTown: this.cityOrTown() || this.betweenTowns() || null,
      betweenTowns: this.betweenTowns() || null,

      // Freeway / rural (individual)
      ruralAtIntersection: this.ruralAtIntersection() || null,
      ruralApproxKm: this.ruralApproxKm() ? Number(this.ruralApproxKm()) : null,
      compassDirection: this.compassDirection() || null,
      ruralFromPoint: this.ruralFrom() || null,
      ruralMarkerRoadSection: this.ruralMarkerRoadSection() || null,
      ruralMarkerKm: this.ruralMarkerKm() || null,
      ruralNextCityTown: this.ruralNextCityTown() || null,

      // Legacy composites
      intersectionWith: intersectionComposite || null,
      ruralFromDescription: ruralComposite || null,
    });
  }
}

function firstSegment(value: string | null | undefined): string {
  return String(value ?? '').split(' | ')[0] ?? '';
}
