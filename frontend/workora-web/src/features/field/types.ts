import type { ExpenseStatusCode } from '@/features/expenses/types';

/** Kind of point on a route. Matches the API's FieldPointKind. */
export const FieldPointKind = { Ping: 1, CheckIn: 2, CheckOut: 3 } as const;
export type FieldPointKindCode = (typeof FieldPointKind)[keyof typeof FieldPointKind];

/** What a visit file is. Matches the API's FieldVisitFileKind. */
export const FieldFileKind = { Signature: 1, Photo: 2 } as const;
export type FieldFileKindCode = (typeof FieldFileKind)[keyof typeof FieldFileKind];

/** The client's signature or a photo on a visit; the image is fetched separately. */
export interface FieldVisitFile {
  id: number;
  kind: FieldFileKindCode;
  contentType: string;
  sizeBytes: number;
  signedBy: string | null;
  takenAt: string;
  latitude: number | null;
  longitude: number | null;
}

export interface FieldVisit {
  id: number;
  employeeId: number;
  employeeName: string;
  employeeCode: string;
  clientName: string;
  purpose: string;
  address: string | null;
  checkInAt: string;
  checkInLatitude: number;
  checkInLongitude: number;
  checkOutAt: string | null;
  checkOutLatitude: number | null;
  checkOutLongitude: number | null;
  km: number;
  notes: string | null;
  isOpen: boolean;
  files: FieldVisitFile[];
}

export interface FieldPoint {
  latitude: number;
  longitude: number;
  at: string;
  kind: FieldPointKindCode;
}

export interface FieldDay {
  date: string;
  employeeId: number;
  employeeName: string;
  visits: FieldVisit[];
  openVisit: FieldVisit | null;
  km: number;
  points: FieldPoint[];
  lastSeenAt: string | null;
  battery: number | null;
}

export interface FieldPerson {
  employeeId: number;
  employeeName: string;
  employeeCode: string;
  lastSeenAt: string;
  lastLatitude: number;
  lastLongitude: number;
  online: boolean;
  openVisitClient: string | null;
  visits: number;
  km: number;
  battery: number | null;
  /** The person's company; with "All my companies" people of several companies are listed (FR-27.4). */
  companyUuid?: string;
  companyName?: string;
}

export interface FieldBoard {
  date: string;
  people: FieldPerson[];
  online: number;
  onVisit: number;
  visits: number;
  km: number;
  canManage: boolean;
}

export interface FieldVisitPage {
  items: FieldVisit[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  km: number;
}

export interface FieldVisitQuery {
  from: string;
  to: string;
  employeeId?: number;
  searchTerm?: string;
  pageNumber: number;
  pageSize: number;
}

export interface Position {
  latitude: number;
  longitude: number;
  accuracy: number | null;
}

/** A travel-allowance claim (FR-27.3); status is the expense claim's. */
export interface TravelClaim {
  id: number;
  status: ExpenseStatusCode;
  amount: number;
  km: number;
  ratePerKm: number;
  rejectionReason: string | null;
}

export interface TravelAllowanceRow {
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  visits: number;
  km: number;
  amount: number;
  claim: TravelClaim | null;
}

export interface TravelAllowanceReport {
  year: number;
  month: number;
  ratePerKm: number;
  rows: TravelAllowanceRow[];
  totalKm: number;
  totalAmount: number;
}

export interface MyTravelAllowance {
  year: number;
  month: number;
  ratePerKm: number;
  visits: number;
  km: number;
  amount: number;
  claim: TravelClaim | null;
  canClaim: boolean;
  whyNot: string | null;
}

export interface PingInput {
  latitude: number;
  longitude: number;
  recordedAt: string;
  accuracyMeters: number | null;
  batteryPercentage?: number | null;
}
