import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { CrashReportStore } from '@features/crash-reports/data-access/crash-report.store';
import { SectionCode } from '@core/models/mars-crash.models';
import { SectionGOfficialFacade } from './section-g-official.facade';

/**
 * Regression: "Save official review" uploaded the signatures first; each upload reloads the report, which reset
 * the form to the last saved (empty) values, so the save stored blanks.
 */
describe('SectionGOfficialFacade · save keeps what was typed', () => {
  const savedReport = { id: 'r1', officialReview: null, location: null, attachments: [] } as any;

  function setup() {
    const report = signal<any>(savedReport);
    const dirty = signal<SectionCode[]>([]);
    const saved: unknown[] = [];
    const fakeStore = {
      report,
      dirtySections: dirty,
      isLocked: signal(false),
      savingSection: signal(null),
      markDirty: (s: SectionCode) => dirty.update(d => (d.includes(s) ? d : [...d, s])),
      setIssues: () => undefined,
      issuesFor: () => [],
      // Like the real store: an upload reloads the report from the server (still without the G fields).
      uploadAttachment: async () => { report.set({ ...savedReport }); TestBed.tick(); await Promise.resolve(); return true; },
      saveSection: async (_s: SectionCode, payload: unknown) => { saved.push(payload); return true; },
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        SectionGOfficialFacade,
        { provide: CrashReportStore, useValue: fakeStore },
      ],
    });
    const facade = TestBed.inject(SectionGOfficialFacade);
    TestBed.tick();
    return { facade, saved, report };
  }

  it('saves the typed fields even though the signature upload reloads the report', async () => {
    const { facade, saved } = setup();
    facade.set('inspectedBySurname', 'Nkosi');
    facade.set('inspectedByRank', 'Sergeant');
    facade.set('occurredObNumber', 'OB 12/11/2026');

    await facade.saveOfficial({ InspectedBySignature: new Blob(['png']) });
    TestBed.tick();

    const payload = saved[0] as Record<string, unknown>;
    expect(payload['inspectedBySurname']).toBe('Nkosi');
    expect(payload['inspectedByRank']).toBe('Sergeant');
    expect(payload['occurredObNumber']).toBe('OB 12/11/2026');
  });

  it('does not overwrite unsaved typing when the report reloads (e.g. after uploading a document)', () => {
    const { facade, report } = setup();
    facade.set('completedBySurname', 'Dlamini');

    report.set({ ...savedReport }); // reload with the old saved values
    TestBed.tick();

    expect(facade.form().completedBySurname).toBe('Dlamini');
  });

  it('shows the saved values when nothing is being edited', () => {
    const { facade, report } = setup();

    report.set({ ...savedReport, officialReview: { inspectedBySurname: 'Mokoena' } });
    TestBed.tick();

    expect(facade.form().inspectedBySurname).toBe('Mokoena');
  });
});
