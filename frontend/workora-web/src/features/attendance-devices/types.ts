/** A registered attendance device, without its key. */
export interface AttendanceDevice {
  id: number;
  uuid: string;
  name: string;
  serialNumber: string | null;
  branchId: string | null;
  branchName: string | null;
  /** The lookup part of the key, to tell keys apart. */
  keyPrefix: string;
  keyIssuedAt: string;
  lastSeenAt: string | null;
  lastPunchAt: string | null;
  isActive: boolean;
  createdAt: string;
}

/** A device with its new key, shown only once. */
export interface IssuedDeviceKey {
  device: AttendanceDevice;
  key: string;
}

export interface DeviceInput {
  name: string;
  serialNumber: string | null;
  branchId: string | null;
}

/** One punch: employee code and the moment, with its offset. */
export interface DevicePunch {
  employeeCode: string;
  punchedAt: string;
}

export interface PunchBatchResult {
  received: number;
  applied: number;
  duplicates: number;
  unknownEmployees: number;
  notEmployed: number;
  outOfRange: number;
  daysUpdated: number;
}

export const PunchOutcomes = { Applied: 1, UnknownEmployee: 2, NotEmployed: 3, OutOfRange: 4 } as const;
export type PunchOutcomeCode = (typeof PunchOutcomes)[keyof typeof PunchOutcomes];

export const PunchSources = { Device: 1, Upload: 2 } as const;
export type PunchSourceCode = (typeof PunchSources)[keyof typeof PunchSources];

export interface AttendancePunch {
  id: number;
  employeeCode: string;
  employeeId: number | null;
  employeeName: string | null;
  punchedAt: string;
  receivedAt: string;
  source: PunchSourceCode;
  outcome: PunchOutcomeCode;
  attendanceDate: string | null;
  deviceId: number | null;
  deviceName: string | null;
}

export interface PunchPage {
  items: AttendancePunch[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface PunchQuery {
  deviceId?: number;
  outcome?: PunchOutcomeCode;
  date?: string;
  pageNumber: number;
  pageSize: number;
}
