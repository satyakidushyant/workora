/** Kind of point on a route. Matches the API's FieldPointKind. */
export const FieldPointKind = { Ping: 1, CheckIn: 2, CheckOut: 3 } as const;
export type FieldPointKindCode = (typeof FieldPointKind)[keyof typeof FieldPointKind];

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

export interface PingInput {
  latitude: number;
  longitude: number;
  recordedAt: string;
  accuracyMeters: number | null;
  batteryPercentage?: number | null;
}
