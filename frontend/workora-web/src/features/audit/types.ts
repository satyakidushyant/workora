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
  companyId: number | null;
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
