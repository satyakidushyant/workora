/** One field of an audit entry: its value before and after (null when it had none). */
export interface AuditChange { field: string; old: string | null; new: string | null }

/** Who did what to which record, when and from where. */
export interface AuditEntry {
  id: number;
  at: string;
  action: string;
  entityName: string;
  entityId: string | null;
  userId: number | null;
  actorEmail: string | null;
  viaSupport: boolean;
  companyId: string | null;
  ipAddress: string | null;
  userAgent: string | null;
  changes: AuditChange[];
}

export interface AuditPage { items: AuditEntry[]; totalCount: number; pageNumber: number; pageSize: number }

export interface AuditOptions { entityNames: string[]; actions: string[]; users: { id: number; email: string }[] }

/** Filters of the audit list and its export; dates are yyyy-MM-dd, both ends included. */
export interface AuditQuery {
  from?: string;
  to?: string;
  entityName?: string;
  entityId?: string;
  action?: string;
  userId?: number;
  searchTerm?: string;
  currentCompanyOnly?: boolean;
  pageNumber?: number;
  pageSize?: number;
}

export interface SignIn { id: number; at: string; email: string; isSuccess: boolean; details: string | null; ipAddress: string; userAgent: string }

export interface SignInPage { items: SignIn[]; totalCount: number; pageNumber: number; pageSize: number; failed: number }

export interface SignInQuery { from?: string; to?: string; success?: boolean; searchTerm?: string; pageNumber?: number; pageSize?: number }

/** A month moved out of the live log into a zip of two CSV files (audit trail and sign-ins). */
export interface AuditArchive {
  id: number;
  periodYear: number;
  periodMonth: number;
  /** "October 2024". */
  month: string;
  entries: number;
  signIns: number;
  sizeBytes: number;
  /** SHA-256 of the zip, checked again before every download. */
  sha256: string;
  archivedAt: string;
}

/** How long the live log keeps entries, what is due to be archived and the archives so far. */
export interface AuditRetention {
  keepMonths: number;
  minMonths: number;
  maxMonths: number;
  /** yyyy-MM-dd: entries before this day are archived. */
  archiveBefore: string;
  /** yyyy-MM-dd of the oldest entry still in the live log; null when it is empty. */
  oldestEntry: string | null;
  /** Months with entries older than the keep period, archived by the next run. */
  dueMonths: number;
  archives: AuditArchive[];
  /** Whether the caller may change the keep period and archive now (the organization owner). */
  canManage: boolean;
}
