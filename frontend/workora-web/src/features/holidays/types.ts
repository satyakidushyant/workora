/** Kind of holiday. Matches the API's HolidayType. */
export const HolidayType = { Public: 1, Optional: 2, Company: 3 } as const;
export type HolidayTypeCode = (typeof HolidayType)[keyof typeof HolidayType];

export interface Holiday {
  id: number;
  name: string;
  date: string;
  type: HolidayTypeCode;
  branchId: number | null;
  branchName: string | null;
  description: string | null;
}

/** Days off every week: 0 Sunday to 6 Saturday. */
export interface WeeklyOff {
  days: number[];
  alternateSaturdays: boolean;
  /** The branch's weekly-off policy; null or absent for the company's weekly days off. */
  policyName?: string | null;
}

/** A named set of weekly days off and the branches that follow it. */
export interface WeeklyOffPolicy {
  id: number;
  name: string;
  days: number[];
  alternateSaturdays: boolean;
  branches: { id: number; name: string }[];
}

export interface WeeklyOffPolicies {
  companyDefault: WeeklyOff;
  policies: WeeklyOffPolicy[];
}

export interface WeeklyOffPolicyInput {
  name: string;
  days: number[];
  alternateSaturdays: boolean;
  branchIds: number[];
}

export interface HolidayCalendar {
  year: number;
  branchId: number | null;
  holidays: Holiday[];
  weeklyOff: WeeklyOff;
  canManage: boolean;
}

export interface HolidayInput {
  name: string;
  date: string;
  type: HolidayTypeCode;
  branchId: number | null;
  description: string | null;
}

export interface HolidayImportResult {
  added: number;
  skipped: { date: string; name: string; reason: string }[];
}
