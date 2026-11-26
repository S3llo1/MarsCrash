import {
  checkDate, checkTime, isSaIdNumber, issuesFromProblem, todaySast, validatePersons, validateSectionA,
  validateSectionB, validateSectionF, validateSectionG,
} from './cr1-validators';

const okA = {
  crashDay: '25', crashMonth: '11', crashYear: '2026', crashHour: '16', crashMinute: '34',
  gpsX: '28.0567', gpsY: '-26.1076', speedLimitKmh: '60', numberOfVehiclesInvolved: '2', formOfCurrent: '1', formOfTotal: '1',
};

describe('CR1 front-end checks (same rules as the API)', () => {
  it('SA ID numbers need 13 digits and a valid check digit', () => {
    expect(isSaIdNumber('8001015009087')).toBe(true);
    expect(isSaIdNumber('9001015800088')).toBe(true);
    expect(isSaIdNumber('9001015800085')).toBe(false); // wrong check digit
    expect(isSaIdNumber('800101500908')).toBe(false);  // 12 digits
  });

  it('dates must be real, complete and (when asked) not in the future', () => {
    expect(checkDate('2026', '02', '30', 'crash date').error).toContain('not a real date');
    expect(checkDate('2026', '11', '', 'crash date').error).toContain('Complete');
    expect(checkDate('', '', '', 'crash date', { required: true }).error).toContain('Enter');
    expect(checkDate('', '', '', 'licence date').error).toBeNull();
    expect(checkDate('2999', '01', '01', 'crash date', { notFuture: true }).error).toContain('future');
    const [y, m, d] = todaySast().split('-');
    expect(checkDate(y, m, d, 'crash date', { notFuture: true }).error).toBeNull();
  });

  it('times are 00–23 : 00–59', () => {
    expect(checkTime('24', '00', 'crash time')).toContain('00–23');
    expect(checkTime('12', '60', 'crash time')).toContain('00–59');
    expect(checkTime('12', '', 'crash time')).toContain('Complete');
    expect(checkTime('07', '05', 'crash time')).toBeNull();
  });

  it('Section A: a valid form passes; problems are all listed', () => {
    expect(validateSectionA(okA)).toEqual([]);
    const issues = validateSectionA({ ...okA, crashYear: '2999', gpsX: '200', gpsY: '', formOfCurrent: '3', formOfTotal: '2', speedLimitKmh: '300' });
    const fields = issues.map(i => i.field);
    expect(fields).toEqual(expect.arrayContaining(['crashDate', 'gpsX', 'gps', 'formOf', 'speedLimitKmh']));
  });

  it('Section B: vehicle letters are single and unique', () => {
    expect(validateSectionB([{ vehicleLetter: 'A', vinNumber: '' }, { vehicleLetter: 'B', vinNumber: '' }])).toEqual([]);
    const issues = validateSectionB([{ vehicleLetter: 'A', vinNumber: '' }, { vehicleLetter: 'a', vinNumber: 'X'.repeat(18) }]);
    expect(issues.map(i => i.message).join(' ')).toContain('Vehicle letter A is used more than once');
    expect(issues.some(i => i.field === 'vinNumber')).toBe(true);
  });

  it('Sections C / E: SA ID, age and licence date', () => {
    const issues = validatePersons(
      [{ partyCode: 'A', idType: 'SA ID', idNumber: '9001015800085', age: '130', licenceIssueDay: '01', licenceIssueMonth: '01', licenceIssueYear: '2999' },
       { partyCode: 'A', idType: 'Passport', idNumber: 'X123', age: '30' }],
      p => `Person ${p.partyCode}`);
    expect(issues.map(i => i.field)).toEqual(expect.arrayContaining(['partyCode', 'idNumber', 'age', 'licenceIssueDate']));
    expect(issues.filter(i => i.field === 'idNumber').length).toBe(1); // a passport number is not checked as an SA ID
  });

  it('Section F: a witness row with details needs a name', () => {
    expect(validateSectionF(1, [{ surnameAndInitials: '', idType: 'SA ID', idNumber: '', cellOrOtherPhone: '0821234567' }])[0].field).toBe('witnessName');
    expect(validateSectionF(1, [{ surnameAndInitials: '', idType: 'SA ID', idNumber: '', cellOrOtherPhone: '' }])).toEqual([]);
  });

  it('Section G: dates not in the future, time complete', () => {
    const issues = validateSectionG({
      dateStampDay: '01', dateStampMonth: '01', dateStampYear: '2999',
      completedDay: '', completedMonth: '', completedYear: '', completedHour: '10', completedMinute: '',
    });
    expect(issues.map(i => i.field)).toEqual(['dateStamp', 'completedTime']);
  });

  it('API field errors become the same list', () => {
    const err = { status: 400, error: { errors: { CrashDate: ['Crash date cannot be in the future.'] } } };
    expect(issuesFromProblem(err)).toEqual([{ field: 'CrashDate', message: 'Crash date cannot be in the future.' }]);
    expect(issuesFromProblem({ status: 500, error: { title: 'x' } })).toEqual([]);
  });
});
