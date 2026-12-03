/** 2 self review, 3 manager review, 5 HR sign-off, 4 final (1 is an unused draft state). */
export type ReviewStatusCode = 1 | 2 | 3 | 4 | 5;
export const ReviewStatus: Record<ReviewStatusCode, string> = {
  1: 'Draft', 2: 'Self review', 3: 'Manager review', 5: 'HR sign-off', 4: 'Final',
};
/** The order reviews move through, for filters. */
export const reviewStatusOrder: ReviewStatusCode[] = [2, 3, 5, 4];

export type CycleStatusCode = 1 | 2;
export type GoalStatusCode = 1 | 2 | 3;
export const GoalStatus: Record<GoalStatusCode, string> = { 1: 'In progress', 2: 'Completed', 3: 'Cancelled' };

export interface CycleCounts {
  total: number;
  selfReview: number;
  managerReview: number;
  readyToFinalize: number;
  finalized: number;
}

export interface Cycle {
  id: number;
  name: string;
  periodStart: string;
  periodEnd: string;
  dueDate: string;
  status: CycleStatusCode;
  closedAt: string | null;
  counts: CycleCounts;
}

export interface ReviewActions {
  selfReview: boolean;
  managerReview: boolean;
  skipSelfReview: boolean;
  returnToManager: boolean;
  finalize: boolean;
  changeReviewer: boolean;
  remove: boolean;
}

export interface Review {
  id: number;
  cycleId: number;
  cycleName: string;
  cycleStatus: CycleStatusCode;
  periodStart: string;
  periodEnd: string;
  dueDate: string;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  reviewerEmployeeId: number | null;
  reviewerName: string | null;
  status: ReviewStatusCode;
  selfRating: number | null;
  selfComments: string | null;
  selfReviewedAt: string | null;
  selfReviewSkipped: boolean;
  managerRating: number | null;
  managerComments: string | null;
  managerReviewedAt: string | null;
  managerReviewedByName: string | null;
  finalRating: number | null;
  finalComments: string | null;
  finalizedAt: string | null;
  finalizedByName: string | null;
  isMine: boolean;
  actions: ReviewActions;
}

export interface CycleDetail {
  cycle: Cycle;
  appraisals: Review[];
}

export interface Page<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface ReviewQuery {
  pageNumber: number;
  pageSize: number;
  cycleId?: number;
  status?: ReviewStatusCode;
  searchTerm?: string;
}

export interface GoalActions {
  edit: boolean;
  progress: boolean;
  cancel: boolean;
}

export interface Goal {
  id: number;
  employeeId: number;
  employeeCode: string;
  employeeName: string;
  title: string;
  description: string | null;
  targetDate: string;
  isOverdue: boolean;
  progress: number;
  status: GoalStatusCode;
  progressNote: string | null;
  progressUpdatedAt: string | null;
  completedAt: string | null;
  setByName: string;
  createdAt: string;
  isMine: boolean;
  actions: GoalActions;
}

export interface GoalQuery {
  pageNumber: number;
  pageSize: number;
  employeeId?: number;
  status?: GoalStatusCode;
  searchTerm?: string;
}

export interface CycleInput {
  name: string;
  periodStart: string;
  periodEnd: string;
  dueDate: string;
}

export interface GoalInput {
  title: string;
  description?: string | null;
  targetDate: string;
  employeeId?: number | null;
}

export type ReviewStep = 'self-review' | 'manager-review' | 'finalize';
