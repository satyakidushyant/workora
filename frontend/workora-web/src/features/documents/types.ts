/** What a document is (backend DocumentCategory). */
export const DocumentCategory = {
  1: 'Aadhaar', 2: 'PAN card', 3: 'Passport', 4: 'Photo', 5: 'Education', 6: 'Experience letter', 7: 'Bank proof',
  8: 'Contract', 9: 'Visa', 10: 'Licence', 11: 'Certificate', 12: 'Insurance', 13: 'Other',
} as const;
export type DocumentCategoryCode = keyof typeof DocumentCategory;

/** Whether HR has checked it (backend DocumentStatus). */
export const DocumentStatus = { 1: 'Waiting for HR', 2: 'Verified', 3: 'Sent back' } as const;
export type DocumentStatusCode = keyof typeof DocumentStatus;

/** 1: expires within 30 days, 2: already expired. */
export type DocumentExpiryCode = 1 | 2;

export interface DocumentActions {
  edit: boolean;
  replaceFile: boolean;
  verify: boolean;
  reject: boolean;
  delete: boolean;
}

export interface DocumentRecord {
  id: number;
  /** Null for a company document. */
  employeeId: number | null;
  employeeName: string | null;
  employeeCode: string | null;
  title: string;
  category: DocumentCategoryCode;
  issueDate: string | null;
  expiryDate: string | null;
  /** Negative when expired; null when it does not expire. */
  daysToExpiry: number | null;
  /** A company document every employee may see. */
  isShared: boolean;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  status: DocumentStatusCode;
  uploadedByName: string | null;
  uploadedAt: string;
  reviewedByName: string | null;
  reviewedAt: string | null;
  rejectReason: string | null;
  isMine: boolean;
  actions: DocumentActions;
}

export interface DocumentCounts {
  toVerify: number;
  expiringSoon: number;
  expired: number;
  total: number;
}

export interface DocumentPage {
  items: DocumentRecord[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  /** Zero for callers without documents.manage. */
  counts: DocumentCounts;
}

export interface EmployeeDocuments {
  documents: DocumentRecord[];
  canUpload: boolean;
}

export interface DocumentQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  employeeId?: number;
  companyOnly?: boolean;
  category?: DocumentCategoryCode;
  status?: DocumentStatusCode;
  expiry?: DocumentExpiryCode;
}

export interface DocumentInput {
  title: string;
  category: DocumentCategoryCode;
  issueDate: string | null;
  expiryDate: string | null;
  isShared: boolean;
}

export interface DocumentUpload extends DocumentInput {
  /** Null for a company document. */
  employeeId: number | null;
}
