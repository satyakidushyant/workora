/** The state of a financial year, as the API names it. */
export type FinancialYearStatus = 'Current' | 'Open' | 'Upcoming' | 'Ended' | 'Closed';

/** What the signed-in user may do with a year right now. */
export interface FinancialYearActions {
  canEdit: boolean;
  canMakeCurrent: boolean;
  canClose: boolean;
  canReopen: boolean;
  canDelete: boolean;
}

export interface FinancialYear {
  /** The year's uuid (FR-AC.17). */
  id: string;
  name: string;
  startDate: string;
  endDate: string;
  months: number;
  isCurrent: boolean;
  isClosed: boolean;
  containsToday: boolean;
  status: FinancialYearStatus;
  actions: FinancialYearActions;
}

export interface SuggestedFinancialYear {
  name: string;
  startDate: string;
  endDate: string;
}

export interface FinancialYearList {
  items: FinancialYear[];
  current: FinancialYear | null;
  suggested: SuggestedFinancialYear;
  fiscalYearStartMonth: number;
  canManage: boolean;
}

export interface FinancialYearInput {
  name: string | null;
  startDate: string;
  endDate: string;
  makeCurrent?: boolean;
}
