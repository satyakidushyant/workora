/** What a policy is about (backend PolicyCategory). */
export const PolicyCategory = {
  1: 'People', 2: 'Leave and attendance', 3: 'Code of conduct', 4: 'IT and security', 5: 'Health and safety', 6: 'Travel and expenses',
  7: 'Pay and benefits', 8: 'Other',
} as const;
export type PolicyCategoryCode = keyof typeof PolicyCategory;

/** Where a policy stands (backend PolicyStatus). */
export const PolicyStatus = { 1: 'Draft', 2: 'Published', 3: 'Archived' } as const;
export type PolicyStatusCode = keyof typeof PolicyStatus;

/** 1: acknowledged, 2: not yet. */
export type PolicyAckFilterCode = 1 | 2;

export interface PolicyActions {
  edit: boolean;
  editDraft: boolean;
  newVersion: boolean;
  discardDraft: boolean;
  publish: boolean;
  archive: boolean;
  restore: boolean;
  delete: boolean;
  acknowledge: boolean;
}

export interface PolicyVersion {
  id: number;
  number: number;
  isPublished: boolean;
  content: string | null;
  fileName: string | null;
  fileSizeBytes: number | null;
  changeNote: string | null;
  effectiveDate: string;
  publishedByName: string | null;
  publishedAt: string | null;
}

export interface PolicyVersionSummary {
  id: number;
  number: number;
  changeNote: string | null;
  effectiveDate: string;
  publishedByName: string | null;
  publishedAt: string | null;
  fileName: string | null;
}

export interface PolicyDetail {
  id: number;
  title: string;
  category: PolicyCategoryCode;
  summary: string | null;
  requiresAcknowledgment: boolean;
  status: PolicyStatusCode;
  current: PolicyVersion | null;
  /** HR only. */
  draft: PolicyVersion | null;
  history: PolicyVersionSummary[];
  myAcknowledgedAt: string | null;
  myAcknowledgedVersion: number | null;
  /** HR only, when the policy asks for acknowledgment. */
  acknowledged: number | null;
  audience: number | null;
  actions: PolicyActions;
}

export interface PolicyListItem {
  id: number;
  title: string;
  category: PolicyCategoryCode;
  summary: string | null;
  requiresAcknowledgment: boolean;
  status: PolicyStatusCode;
  currentVersion: number | null;
  effectiveDate: string | null;
  publishedAt: string | null;
  hasDraft: boolean;
  myAcknowledgedAt: string | null;
  needsMyAcknowledgment: boolean;
  acknowledged: number | null;
  audience: number | null;
}

export interface PolicyCounts {
  published: number;
  drafts: number;
  archived: number;
  toAcknowledge: number;
}

export interface PolicyPage {
  items: PolicyListItem[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  counts: PolicyCounts;
}

export interface PolicyQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  status?: PolicyStatusCode;
  category?: PolicyCategoryCode;
  toAcknowledge?: boolean;
}

export interface PolicyAckRow {
  employeeId: number;
  employeeName: string;
  employeeCode: string;
  departmentName: string | null;
  acknowledgedAt: string | null;
}

export interface PolicyAckPage {
  items: PolicyAckRow[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  versionNumber: number;
  acknowledged: number;
  audience: number;
}

export interface PolicyAckQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  filter?: PolicyAckFilterCode;
  departmentId?: string;
}

export interface PolicyDetailsInput {
  title: string;
  category: PolicyCategoryCode;
  summary: string | null;
  requiresAcknowledgment: boolean;
}

export interface PolicyCreateInput extends PolicyDetailsInput {
  content: string | null;
  effectiveDate: string | null;
}

export interface PolicyDraftInput {
  content: string | null;
  changeNote: string | null;
  effectiveDate: string | null;
}
