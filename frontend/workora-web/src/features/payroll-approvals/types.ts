/** A level of the company's payroll approval chain (FR-28.3). */
export interface ApprovalLevel {
  level: number;
  name: string;
  roleId: number;
  roleName: string;
}

/** A role that may sign a level (it may approve payroll). */
export interface ApproverRole {
  id: number;
  name: string;
}

export interface ApprovalSetup {
  levels: ApprovalLevel[];
  roles: ApproverRole[];
}

/** A level to save. */
export interface ApprovalLevelInput {
  name: string;
  roleId: number;
}

export type ApprovalStepStatus = 'Signed' | 'Waiting' | 'Later';

export interface ApprovalStep {
  level: number;
  name: string;
  roleName: string;
  status: ApprovalStepStatus;
  signedBy: string | null;
  signedAt: string | null;
}

export interface ApprovalHistoryEntry {
  action: 'Approved' | 'SentBack';
  level: number;
  levelName: string;
  by: string;
  at: string;
  comment: string | null;
}

/** Where a run stands in the chain and what the signed-in user may do. */
export interface RunApprovals {
  steps: ApprovalStep[];
  /** The level waiting to sign, or null. */
  waiting: string | null;
  canApprove: boolean;
  canSendBack: boolean;
  cannotApproveReason: string | null;
  /** Newest first. */
  history: ApprovalHistoryEntry[];
}
