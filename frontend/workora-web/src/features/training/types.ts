export const TrainingCategory = { 1: 'Technical', 2: 'Soft skills', 3: 'Compliance', 4: 'Safety', 5: 'Induction', 6: 'Leadership', 7: 'Other' } as const;
export type TrainingCategoryCode = 1 | 2 | 3 | 4 | 5 | 6 | 7;

export const TrainingMode = { 1: 'Classroom', 2: 'Online', 3: 'External' } as const;
export type TrainingModeCode = 1 | 2 | 3;

export const TrainingProgramStatus = { 1: 'Draft', 2: 'Open', 3: 'Completed', 4: 'Cancelled' } as const;
export type TrainingProgramStatusCode = 1 | 2 | 3 | 4;

export const TrainingEnrollmentStatus = { 1: 'Enrolled', 2: 'Completed', 3: 'Not completed', 4: 'Withdrawn' } as const;
export type TrainingEnrollmentStatusCode = 1 | 2 | 3 | 4;

export interface TrainingProgram {
  id: number;
  title: string;
  description: string | null;
  category: TrainingCategoryCode;
  mode: TrainingModeCode;
  trainerName: string;
  /** Room, address or meeting link. */
  location: string | null;
  startDate: string;
  endDate: string;
  /** Null: no seat limit. */
  capacity: number | null;
  allowSelfEnrol: boolean;
  status: TrainingProgramStatusCode;
  completedAt: string | null;
  cancelReason: string | null;
  enrolled: number;
  seatsLeft: number | null;
  completed: number;
  averageRating: number | null;
  feedbackCount: number;
}

/** What the signed-in user may do with a program (worked out by the server). */
export interface TrainingProgramActions {
  edit: boolean;
  publish: boolean;
  complete: boolean;
  cancel: boolean;
  nominate: boolean;
  /** Sign themselves up. */
  enrol: boolean;
}

/** What the signed-in user may do with one enrolment (worked out by the server). */
export interface TrainingEnrollmentActions {
  withdraw: boolean;
  recordOutcome: boolean;
  giveFeedback: boolean;
}

export interface TrainingEnrollment {
  id: number;
  employeeId: number;
  employeeName: string;
  employeeCode: string;
  departmentName: string | null;
  status: TrainingEnrollmentStatusCode;
  /** Null: they signed up themselves. */
  nominatedByName: string | null;
  enrolledAt: string;
  completedAt: string | null;
  score: number | null;
  rating: number | null;
  /** Shown only to HR and the author. */
  feedback: string | null;
  feedbackAt: string | null;
  isMine: boolean;
  actions: TrainingEnrollmentActions;
}

export interface TrainingProgramDetail {
  program: TrainingProgram;
  enrollments: TrainingEnrollment[];
  actions: TrainingProgramActions;
  /** The signed-in user's own seat, if any. */
  mine: TrainingEnrollment | null;
}

export interface TrainingCounts {
  upcoming: number;
  running: number;
  drafts: number;
  completedThisYear: number;
}

export interface TrainingProgramPage {
  items: TrainingProgram[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  counts: TrainingCounts;
}

export interface TrainingProgramQuery {
  pageNumber: number;
  pageSize: number;
  status?: TrainingProgramStatusCode;
  category?: TrainingCategoryCode;
  upcomingOnly?: boolean;
  searchTerm?: string;
}

/** One program an employee is or was in. */
export interface TrainingRecord {
  program: TrainingProgram;
  enrollment: TrainingEnrollment;
}

export interface MyTraining {
  records: TrainingRecord[];
  /** Open programs the caller can still sign up for. */
  signUps: TrainingProgram[];
}

export interface TrainingProgramInput {
  title: string;
  description: string | null;
  category: TrainingCategoryCode;
  mode: TrainingModeCode;
  trainerName: string;
  location: string | null;
  startDate: string;
  endDate: string;
  capacity: number | null;
  allowSelfEnrol: boolean;
}

/** Someone the caller may nominate. */
export interface TrainingNominee {
  employeeId: number;
  name: string;
  employeeCode: string;
  departmentName: string | null;
  enrolled: boolean;
}
