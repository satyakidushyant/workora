import { describe, expect, it } from 'vitest';
import { checkImportFile, importSummary, visibleImportRows } from './format';
import type { EmployeeImportPreview, EmployeeImportRow } from './types';

const row = (n: number, problems: EmployeeImportRow['problems'] = []): EmployeeImportRow => ({
  row: n, name: 'Asha Rao', email: `a${n}@x.com`, branch: 'HQ', department: 'Engineering', designation: 'Engineer', joiningDate: '2026-04-01', problems,
});
const preview = (rows: EmployeeImportRow[]): EmployeeImportPreview => {
  const withProblems = rows.filter((r) => r.problems.length > 0).length;
  return { total: rows.length, ready: rows.length - withProblems, withProblems, canImport: withProblems === 0, problem: null, rows };
};

describe('checkImportFile', () => {
  it('takes .xlsx and .csv files up to 2 MB', () => {
    expect(checkImportFile({ name: 'staff.XLSX', size: 10 })).toBeNull();
    expect(checkImportFile({ name: 'staff.csv', size: 2 * 1024 * 1024 })).toBeNull();
  });

  it('refuses other, empty and large files', () => {
    expect(checkImportFile({ name: 'staff.xls', size: 10 })).toMatch(/xlsx/);
    expect(checkImportFile({ name: 'staff.csv', size: 0 })).toBe('The file is empty.');
    expect(checkImportFile({ name: 'staff.csv', size: 2 * 1024 * 1024 + 1 })).toBe('The file is larger than 2 MB.');
  });
});

describe('importSummary', () => {
  it('counts ready rows and rows with problems', () => {
    expect(importSummary(preview([row(2)]))).toBe('1 employee ready');
    expect(importSummary(preview([row(2), row(3)]))).toBe('2 employees ready');
    expect(importSummary(preview([row(2), row(3, [{ field: 'Email', message: 'Required.' }])]))).toBe('1 of 2 ready · 1 with problems');
    expect(importSummary(preview([]))).toBe('No employees found');
  });
});

describe('visibleImportRows', () => {
  it('can show only rows with problems', () => {
    const rows = [row(2), row(3, [{ field: 'Email', message: 'Required.' }])];
    expect(visibleImportRows(rows, false)).toHaveLength(2);
    expect(visibleImportRows(rows, true).map((r) => r.row)).toEqual([3]);
  });
});
