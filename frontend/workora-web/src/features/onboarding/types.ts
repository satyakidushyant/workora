export const OnboardingOwner = { 1: 'HR', 2: 'IT', 3: 'Admin', 4: 'Manager', 5: 'Employee' } as const;
export type OnboardingOwnerCode = 1 | 2 | 3 | 4 | 5;

export const OnboardingDocument = { 1: 'Aadhaar card', 2: 'PAN card', 3: 'Photo', 4: 'Education certificates', 5: 'Bank proof', 6: 'Other document' } as const;
export type OnboardingDocumentCode = 1 | 2 | 3 | 4 | 5 | 6;

export const OnboardingStatus = { 1: 'In progress', 2: 'Completed', 3: 'Cancelled' } as const;
export type OnboardingStatusCode = 1 | 2 | 3;

export const OnboardingItemStatus = { 1: 'To do', 2: 'To check', 3: 'Done', 4: 'Not needed' } as const;
export type OnboardingItemStatusCode = 1 | 2 | 3 | 4;

/** An item of the company's onboarding checklist (the template). */
export interface ChecklistItem {
  id: number;
  title: string;
  description: string | null;
  owner: OnboardingOwnerCode;
  isMandatory: boolean;
  /** Days from the joining date; negative is before joining. */
  dueDays: number;
  documentType: OnboardingDocumentCode | null;
  sortOrder: number;
}

export interface ChecklistItemInput {
  title: string;
  description: string | null;
  owner: OnboardingOwnerCode;
  isMandatory: boolean;
  dueDays: number;
  documentType: OnboardingDocumentCode | null;
}

/** What the signed-in user may do with an onboarding (worked out by the server). */
export interface OnboardingActions {
  cancel: boolean;
  addItem: boolean;
}

/** What the signed-in user may do with one item (worked out by the server). */
export interface OnboardingItemActions {
  upload: boolean;
  complete: boolean;
  sendBack: boolean;
  waive: boolean;
  reopen: boolean;
  download: boolean;
}

export interface OnboardingItem {
  id: number;
  title: string;
  description: string | null;
  owner: OnboardingOwnerCode;
  isMandatory: boolean;
  dueDate: string;
  documentType: OnboardingDocumentCode | null;
  status: OnboardingItemStatusCode;
  hasFile: boolean;
  fileName: string | null;
  submittedAt: string | null;
  /** Why it was sent back or waived. */
  note: string | null;
  completedByName: string | null;
  completedAt: string | null;
  isOverdue: boolean;
  actions: OnboardingItemActions;
}

export interface Onboarding {
  id: number;
  employeeId: number;
  employeeName: string;
  employeeCode: string;
  departmentName: string | null;
  designationTitle: string | null;
  startDate: string;
  status: OnboardingStatusCode;
  completedAt: string | null;
  cancelReason: string | null;
  total: number;
  done: number;
  toCheck: number;
  overdue: number;
  nextDueDate: string | null;
}

export interface OnboardingDetail {
  onboarding: Onboarding;
  items: OnboardingItem[];
  actions: OnboardingActions;
  /** The signed-in user is the new joiner. */
  isSelf: boolean;
}

export interface EmployeeOnboarding {
  onboarding: OnboardingDetail | null;
  canStart: boolean;
}

export interface OnboardingCounts {
  inProgress: number;
  overdue: number;
  documentsToCheck: number;
  completedThisMonth: number;
}

export interface OnboardingPage {
  items: Onboarding[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  counts: OnboardingCounts;
}

export interface OnboardingQuery {
  pageNumber: number;
  pageSize: number;
  status?: OnboardingStatusCode;
  overdueOnly?: boolean;
  searchTerm?: string;
}

export interface ExtraItemInput {
  title: string;
  description: string | null;
  owner: OnboardingOwnerCode;
  isMandatory: boolean;
  dueDate: string;
  documentType: OnboardingDocumentCode | null;
}

export type ItemMove = 'complete' | 'send-back' | 'waive' | 'reopen';
