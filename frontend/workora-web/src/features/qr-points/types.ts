import type { AttendanceRecord } from '@/features/attendance/types';

/** A place that shows a changing QR code for checking in (FR-17.6), without its display key. */
export interface QrPoint {
  uuid: string;
  name: string;
  branchId: number | null;
  branchName: string | null;
  /** The lookup part of the display key, to tell links apart. */
  keyPrefix: string;
  keyIssuedAt: string;
  lastUsedAt: string | null;
  isActive: boolean;
  createdAt: string;
}

/** A point with its new display key, shown only once. */
export interface IssuedQrLink {
  point: QrPoint;
  displayKey: string;
}

export interface QrPointInput {
  name: string;
  branchId: number | null;
}

/** What the gate screen shows. */
export interface QrDisplayCode {
  pointName: string;
  branchName: string | null;
  companyName: string | null;
  code: string;
  expiresAt: string;
  refreshSeconds: number;
}

export type QrPunchAction = 'checkIn' | 'checkOut' | 'none';

export interface QrPunchResult {
  action: QrPunchAction;
  record: AttendanceRecord;
  pointName: string;
}
