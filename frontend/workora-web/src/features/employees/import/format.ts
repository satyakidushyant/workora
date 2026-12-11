import type { EmployeeImportPreview, EmployeeImportRow } from './types';

/** Accepted file types for the file picker. */
export const IMPORT_ACCEPT = '.xlsx,.csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet,text/csv';

/** Largest file the server takes (2 MB). */
export const MAX_IMPORT_BYTES = 2 * 1024 * 1024;

/** Checks the file before uploading it; returns the reason it can't be used, or null. */
export function checkImportFile(file: { name: string; size: number }): string | null {
  if (!/\.(xlsx|csv)$/i.test(file.name)) return 'Choose an Excel (.xlsx) or CSV (.csv) file.';
  if (file.size === 0) return 'The file is empty.';
  if (file.size > MAX_IMPORT_BYTES) return 'The file is larger than 2 MB.';
  return null;
}

/** "12 employees ready" or "10 of 12 ready · 2 with problems". */
export function importSummary(p: EmployeeImportPreview): string {
  const noun = (n: number) => (n === 1 ? 'employee' : 'employees');
  if (p.total === 0) return 'No employees found';
  if (p.withProblems === 0) return `${p.total} ${noun(p.total)} ready`;
  return `${p.ready} of ${p.total} ready · ${p.withProblems} with problems`;
}

/** Rows to show: all of them, or only those with problems. */
export function visibleImportRows(rows: EmployeeImportRow[], onlyProblems: boolean): EmployeeImportRow[] {
  return onlyProblems ? rows.filter((r) => r.problems.length > 0) : rows;
}
