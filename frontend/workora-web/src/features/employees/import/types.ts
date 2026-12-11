import type { FieldError } from '@workora/shared/types/api';

/** One checked row of an employee import file; problems are keyed by column header. */
export interface EmployeeImportRow {
  row: number;
  name: string;
  email: string;
  branch: string | null;
  department: string | null;
  designation: string | null;
  joiningDate: string | null;
  problems: FieldError[];
}

/** What importing a file would do; `problem` is a problem with the whole file or the plan's seats. */
export interface EmployeeImportPreview {
  total: number;
  ready: number;
  withProblems: number;
  canImport: boolean;
  problem: string | null;
  rows: EmployeeImportRow[];
}

export interface EmployeeImportResult {
  imported: number;
}
