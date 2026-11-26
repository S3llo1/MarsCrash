/**
 * Front-end checks for the CR1 sections, mirroring the API's FluentValidation rules
 * (src/MarsCrash.Application/Validation). They run before Save so the officer sees every problem at once;
 * the API still validates, and its field errors are shown in the same list.
 */

/** One problem to fix before saving. `field` names the form field for screen readers and tests. */
export interface FormIssue {
  field: string;
  message: string;
}

// ───────────── Rules (same as ValidationRules.cs) ─────────────

/** 13-digit SA ID number with a valid Luhn check digit. */
export function isSaIdNumber(value: string | null | undefined): boolean {
  const v = (value ?? '').trim();
  if (!/^\d{13}$/.test(v)) return false;
  let sum = 0;
  for (let i = 0; i < 13; i++) {
    let d = Number(v[12 - i]);
    if (i % 2 === 1) { d *= 2; if (d > 9) d -= 9; }
    sum += d;
  }
  return sum % 10 === 0;
}

export function isSaIdType(idType: string | null | undefined): boolean {
  return ['SA ID', 'ID', 'RSA ID'].includes((idType ?? '').trim().toUpperCase());
}

/** Today in South Africa (UTC+2), so a late-evening crash is never "in the future". */
export function todaySast(now = new Date()): string {
  return new Date(now.getTime() + 2 * 3600_000).toISOString().slice(0, 10);
}

/**
 * Checks split day / month / year boxes. Returns null when all are empty (an optional date), the ISO date when
 * valid, or an error message.
 */
export function checkDate(
  y: string, m: string, d: string, label: string, opts: { required?: boolean; notFuture?: boolean; notBefore?: string } = {},
): { iso: string | null; error: string | null } {
  if (!y && !m && !d) return { iso: null, error: opts.required ? `Enter the ${label}.` : null };
  if (!y || !m || !d) return { iso: null, error: `Complete the ${label} (day, month and year).` };
  const year = Number(y.length === 2 ? `20${y}` : y), month = Number(m), day = Number(d);
  const date = new Date(Date.UTC(year, month - 1, day));
  const real = date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day;
  if (!Number.isInteger(year) || !real) return { iso: null, error: `The ${label} is not a real date.` };
  const iso = date.toISOString().slice(0, 10);
  if (opts.notBefore && iso < opts.notBefore) return { iso, error: `The ${label} is too far in the past.` };
  if (opts.notFuture && iso > todaySast()) return { iso, error: `The ${label} cannot be in the future.` };
  return { iso, error: null };
}

/** Hour and minute boxes: both or neither; 00–23 and 00–59. */
export function checkTime(h: string, min: string, label: string, required = false): string | null {
  if (!h && !min) return required ? `Enter the ${label}.` : null;
  if (!h || !min) return `Complete the ${label} (hours and minutes).`;
  const hh = Number(h), mm = Number(min);
  if (!Number.isInteger(hh) || hh < 0 || hh > 23) return `The ${label} hour must be 00–23.`;
  if (!Number.isInteger(mm) || mm < 0 || mm > 59) return `The ${label} minutes must be 00–59.`;
  return null;
}

/** Optional whole number within a range. */
export function checkRange(value: string, label: string, min: number, max: number): string | null {
  if (!String(value ?? '').trim()) return null;
  const n = Number(value);
  if (!Number.isFinite(n)) return `${label} must be a number.`;
  if (n < min || n > max) return `${label} must be ${min}–${max}.`;
  return null;
}

/** Labels that appear more than once (vehicle letters, party codes). */
export function duplicates(values: string[]): string[] {
  const seen = new Set<string>(), twice = new Set<string>();
  for (const v of values.map(x => x.trim().toUpperCase()).filter(Boolean)) (seen.has(v) ? twice : seen).add(v);
  return [...twice];
}

// ───────────── Section checks ─────────────

export interface SectionAInput {
  crashDay: string; crashMonth: string; crashYear: string;
  crashHour: string; crashMinute: string;
  gpsX: string; gpsY: string;
  speedLimitKmh: string; numberOfVehiclesInvolved: string;
  formOfCurrent: string; formOfTotal: string;
}

export function validateSectionA(a: SectionAInput): FormIssue[] {
  const issues: FormIssue[] = [];
  const date = checkDate(a.crashYear, a.crashMonth, a.crashDay, 'crash date', { required: true, notFuture: true, notBefore: '2000-01-01' });
  if (date.error) issues.push({ field: 'crashDate', message: date.error });
  const time = checkTime(a.crashHour, a.crashMinute, 'crash time', true);
  if (time) issues.push({ field: 'crashTime', message: time });

  const x = checkRange(a.gpsX, 'X co-ordinate (longitude)', -180, 180);
  if (x) issues.push({ field: 'gpsX', message: x });
  const y = checkRange(a.gpsY, 'Y co-ordinate (latitude)', -90, 90);
  if (y) issues.push({ field: 'gpsY', message: y });
  if (!!a.gpsX.trim() !== !!a.gpsY.trim()) issues.push({ field: 'gps', message: 'Enter both GPS co-ordinates, or neither.' });

  const speed = checkRange(a.speedLimitKmh, 'Speed limit', 0, 200);
  if (speed) issues.push({ field: 'speedLimitKmh', message: speed });
  const vehicles = checkRange(a.numberOfVehiclesInvolved, 'Number of vehicles', 0, 99);
  if (vehicles) issues.push({ field: 'numberOfVehiclesInvolved', message: vehicles });

  const cur = checkRange(a.formOfCurrent, 'Form number', 1, 99), tot = checkRange(a.formOfTotal, 'Number of forms', 1, 99);
  if (cur) issues.push({ field: 'formOfCurrent', message: cur });
  if (tot) issues.push({ field: 'formOfTotal', message: tot });
  if (!cur && !tot && a.formOfCurrent && a.formOfTotal && Number(a.formOfCurrent) > Number(a.formOfTotal))
    issues.push({ field: 'formOf', message: `"Form ${a.formOfCurrent} of ${a.formOfTotal}": the first number can't be larger.` });
  return issues;
}

export function validateSectionB(vehicles: { vehicleLetter: string; vinNumber: string }[]): FormIssue[] {
  const issues: FormIssue[] = [];
  for (const d of duplicates(vehicles.map(v => v.vehicleLetter)))
    issues.push({ field: 'vehicleLetter', message: `Vehicle letter ${d} is used more than once.` });
  vehicles.forEach(v => {
    if (!/^[A-Za-z]$/.test(v.vehicleLetter.trim())) issues.push({ field: 'vehicleLetter', message: `"${v.vehicleLetter}" is not a vehicle letter (A–Z).` });
    if (v.vinNumber.trim().length > 17) issues.push({ field: 'vinNumber', message: `Vehicle ${v.vehicleLetter}: the VIN has at most 17 characters.` });
  });
  return issues;
}

export interface PersonInput {
  partyCode: string;
  idType: string; idNumber: string; age: string;
  licenceIssueDay?: string; licenceIssueMonth?: string; licenceIssueYear?: string;
}

/** Sections C (drivers / passengers) and E (pedestrians / cyclists). */
export function validatePersons(persons: PersonInput[], who: (p: PersonInput) => string): FormIssue[] {
  const issues: FormIssue[] = [];
  for (const d of duplicates(persons.map(p => p.partyCode)))
    issues.push({ field: 'partyCode', message: `Party code ${d} is used more than once.` });
  for (const p of persons) {
    const name = who(p);
    if (p.idNumber.trim() && isSaIdType(p.idType) && !isSaIdNumber(p.idNumber))
      issues.push({ field: 'idNumber', message: `${name}: the SA ID number needs 13 digits and a valid check digit.` });
    const age = checkRange(p.age, `${name}: age`, 0, 120);
    if (age) issues.push({ field: 'age', message: age });
    if (p.licenceIssueYear !== undefined) {
      const d = checkDate(p.licenceIssueYear ?? '', p.licenceIssueMonth ?? '', p.licenceIssueDay ?? '', `${name}'s licence issue date`, { notFuture: true });
      if (d.error) issues.push({ field: 'licenceIssueDate', message: d.error });
    }
  }
  return issues;
}

export interface WitnessInput { surnameAndInitials: string; idType: string; idNumber: string; cellOrOtherPhone: string; }

export function validateSectionF(majorCount: number, witnesses: WitnessInput[]): FormIssue[] {
  const issues: FormIssue[] = [];
  if (majorCount > 1) issues.push({ field: 'majorFactor', message: 'Encircle only ONE major contributory factor.' });
  witnesses.forEach((w, i) => {
    const started = !!(w.idNumber.trim() || w.cellOrOtherPhone.trim());
    if (started && !w.surnameAndInitials.trim())
      issues.push({ field: 'witnessName', message: `Witness ${i + 1}: add the surname and initials, or clear the row.` });
    if (w.idNumber.trim() && isSaIdType(w.idType) && !isSaIdNumber(w.idNumber))
      issues.push({ field: 'witnessIdNumber', message: `Witness ${i + 1}: the SA ID number needs 13 digits and a valid check digit.` });
  });
  return issues;
}

export interface SectionGInput {
  dateStampDay: string; dateStampMonth: string; dateStampYear: string;
  completedDay: string; completedMonth: string; completedYear: string;
  completedHour: string; completedMinute: string;
}

export function validateSectionG(g: SectionGInput): FormIssue[] {
  const issues: FormIssue[] = [];
  const stamp = checkDate(g.dateStampYear, g.dateStampMonth, g.dateStampDay, 'office date stamp', { notFuture: true });
  if (stamp.error) issues.push({ field: 'dateStamp', message: stamp.error });
  const done = checkDate(g.completedYear, g.completedMonth, g.completedDay, '"completed" date', { notFuture: true });
  if (done.error) issues.push({ field: 'completedDate', message: done.error });
  const time = checkTime(g.completedHour, g.completedMinute, '"completed" time');
  if (time) issues.push({ field: 'completedTime', message: time });
  return issues;
}

// ───────────── API errors in the same list ─────────────

/** Turns a 400 ValidationProblem from the API into the same issue list (nothing for other errors). */
export function issuesFromProblem(err: unknown): FormIssue[] {
  const errors = (err as { error?: { errors?: Record<string, string[]> }; status?: number })?.error?.errors;
  if (!errors) return [];
  return Object.entries(errors).flatMap(([field, messages]) => messages.map(message => ({ field, message })));
}
