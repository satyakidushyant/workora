import { describe, expect, it } from 'vitest';
import { actionLabel, actionTone, browserOf, changeSummary, cleanQuery, day, historyHref, keepChoices, recordNumber, shortHash, shown, shownChange, tabFromQuery, words } from './format';
import { AuditMessages } from './messages';
import type { AuditEntry } from './types';

const entry = (fields: string[]): AuditEntry => ({
  id: 1, at: '2026-04-01T10:00:00Z', action: 'Updated', entityName: 'Employee', entityId: '5', userId: 'u-2', actorEmail: 'hr@acme.test',
  viaSupport: false, companyId: 'c-1', ipAddress: '::1', userAgent: null, changes: fields.map((field) => ({ field, old: null, new: 'x' })),
});

describe('words', () => {
  it('splits code names into words', () => {
    expect(words('LeaveRequest')).toBe('Leave request');
    expect(words('PANNumber')).toBe('PAN number');
    expect(words('DateOfBirth')).toBe('Date of birth');
    expect(words('Name')).toBe('Name');
  });
});

describe('actions', () => {
  it('reads actions in words with a tone', () => {
    expect(actionLabel('Created')).toBe('Added');
    expect(actionLabel('SupportAccess')).toBe('Support viewed');
    expect(actionLabel('Disbursed')).toBe('Disbursed');
    expect(actionTone('Deleted')).toBe('danger');
    expect(actionTone('SupportWrite')).toBe('neutral');
  });
});

describe('changeSummary', () => {
  it('lists up to three fields', () => {
    expect(changeSummary(entry(['FirstName', 'City']), AuditMessages.More)).toBe('First name, City');
    expect(changeSummary(entry(['A', 'B', 'C', 'D', 'E']), AuditMessages.More)).toBe('A, B, C +2 more');
  });
});

describe('browserOf', () => {
  it('names common browsers', () => {
    expect(browserOf('Mozilla/5.0 (Windows NT 10.0) AppleWebKit/537.36 Chrome/131.0 Safari/537.36 Edg/131.0')).toBe('Edge');
    expect(browserOf('Mozilla/5.0 AppleWebKit/537.36 Chrome/131.0 Safari/537.36')).toBe('Chrome');
    expect(browserOf('Mozilla/5.0 Gecko/20100101 Firefox/133.0')).toBe('Firefox');
    expect(browserOf('unknown')).toBe('—');
    expect(browserOf('Python-urllib/3.11')).toBe('Python-urllib/3.11');
  });
});

describe('helpers', () => {
  it('shows empty values as a dash and drops empty filters', () => {
    expect(shown(null)).toBe('—');
    expect(shown('')).toBe('—');
    expect(shown('Pune')).toBe('Pune');
    expect(cleanQuery({ from: '2026-04-01', action: '', userId: undefined, currentCompanyOnly: false, pageNumber: 1 })).toEqual({ from: '2026-04-01', pageNumber: 1 });
  });
});

describe('records known by uuid (FR-AC.17)', () => {
  const a = '4b3dc240-2f7f-4788-8f5c-1805306d17f3';
  const b = '5b3dc240-2f7f-4788-8f5c-1805306d17f3';

  it('never shows the uuid', () => {
    expect(recordNumber(a)).toBeNull();
    expect(recordNumber('12')).toBe('12');
    expect(recordNumber(null)).toBeNull();
    expect(AuditMessages.HistoryOf('Employee', recordNumber(a))).not.toContain(a);
    expect(AuditMessages.HistoryOf('Payroll run', recordNumber('12'))).toBe('History of Payroll run 12');
  });

  it('says that a field points at a record, and whether it changed', () => {
    expect(shownChange({ old: null, new: a })).toEqual({ old: '—', new: AuditMessages.LinkedRecord });
    expect(shownChange({ old: a, new: null })).toEqual({ old: AuditMessages.LinkedRecord, new: '—' });
    expect(shownChange({ old: a, new: b })).toEqual({ old: AuditMessages.LinkedRecord, new: AuditMessages.OtherLinkedRecord });
    expect(shownChange({ old: 'Pune', new: '12' })).toEqual({ old: 'Pune', new: '12' });
  });
});

describe('retention', () => {
  it('offers whole years, 18 months and the current value', () => {
    expect(keepChoices(12, 96, 24)).toEqual([12, 18, 24, 36, 48, 60, 72, 84, 96]);
    expect(keepChoices(12, 96, 30)).toEqual([12, 18, 24, 30, 36, 48, 60, 72, 84, 96]);
    expect(keepChoices(12, 36, 99)).toEqual([12, 18, 24, 36]);
  });

  it('says the keep period and days plainly', () => {
    expect(AuditMessages.Months(24)).toBe('24 months (2 years)');
    expect(AuditMessages.Months(12)).toBe('12 months (1 year)');
    expect(AuditMessages.Months(18)).toBe('18 months');
    expect(AuditMessages.Due(1)).toBe('1 month is due to be archived.');
    expect(day('2024-12-01')).toBe('1 Dec 2024');
    expect(shortHash('a'.repeat(64))).toBe('aaaaaaaaaaaa');
  });

  it('links to a record history and reads the tab from the address', () => {
    expect(historyHref('Employee', '12')).toBe('/app/audit?entity=Employee&id=12');
    expect(historyHref('Leave Request', 'a/b')).toBe('/app/audit?entity=Leave%20Request&id=a%2Fb');
    expect(tabFromQuery('signins')).toBe('signins');
    expect(tabFromQuery('archive')).toBe('archive');
    expect(tabFromQuery(null)).toBe('changes');
    expect(tabFromQuery('<x>')).toBe('changes');
  });
});
