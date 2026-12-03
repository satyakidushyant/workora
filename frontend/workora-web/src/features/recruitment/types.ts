import type { EmploymentType } from '@/features/employees/types';

export const JobStatus = { 1: 'Draft', 2: 'Open', 3: 'Closed', 4: 'On hold' } as const;
export type JobStatusCode = 1 | 2 | 3 | 4;

export const CandidateStage = { 1: 'Applied', 2: 'Screening', 3: 'Interview', 4: 'Offered', 5: 'Hired', 6: 'Rejected', 7: 'Withdrawn' } as const;
export type CandidateStageCode = 1 | 2 | 3 | 4 | 5 | 6 | 7;

export const InterviewStatus = { 1: 'Scheduled', 2: 'Done', 3: 'Cancelled' } as const;
export type InterviewStatusCode = 1 | 2 | 3;

export const InterviewResult = { 1: 'Passed', 2: 'Not a fit', 3: 'Undecided' } as const;
export type InterviewResultCode = 1 | 2 | 3;

export const OfferStatus = { 1: 'Draft', 2: 'Sent', 3: 'Accepted', 4: 'Declined', 5: 'Withdrawn', 6: 'Link expired' } as const;
export type OfferStatusCode = 1 | 2 | 3 | 4 | 5 | 6;

export type EmploymentTypeCode = keyof typeof EmploymentType;

/** What the signed-in user may do now (worked out by the server). */
export interface JobActions { edit: boolean; publish: boolean; hold: boolean; close: boolean; reopen: boolean; addCandidate: boolean }
export interface CandidateActions {
  edit: boolean; screen: boolean; shortlist: boolean; reject: boolean; withdraw: boolean; reconsider: boolean;
  schedule: boolean; note: boolean; offer: boolean; hire: boolean;
}
export interface InterviewActions { reschedule: boolean; cancel: boolean; feedback: boolean }
export interface OfferActions { edit: boolean; send: boolean; resend: boolean; withdraw: boolean }

export interface StageCounts {
  applied: number; screening: number; interview: number; offered: number; hired: number; rejected: number; withdrawn: number;
  active: number; total: number;
}

export interface Job {
  id: number;
  title: string;
  departmentId: number;
  departmentName: string;
  employmentType: EmploymentTypeCode;
  location: string;
  experienceYearsMin: number;
  experienceYearsMax: number;
  salaryMin: number | null;
  salaryMax: number | null;
  openings: number;
  status: JobStatusCode;
  closingDate: string | null;
  description: string;
  requirements: string;
  createdAt: string;
  counts: StageCounts;
  actions: JobActions;
}

export interface RecruitmentCounts { openJobs: number; activeCandidates: number; upcomingInterviews: number; offersOut: number }

export interface Page<T> { items: T[]; totalCount: number; pageNumber: number; pageSize: number }
export interface JobPage extends Page<Job> { counts: RecruitmentCounts }

export interface Candidate {
  id: number;
  jobPostingId: number;
  jobTitle: string;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  phone: string | null;
  source: string | null;
  resumeUrl: string | null;
  stage: CandidateStageCode;
  rejectionReason: string | null;
  appliedAt: string;
  employeeId: number | null;
  hiredAt: string | null;
  nextInterviewAt: string | null;
  offerStatus: OfferStatusCode | null;
  actions: CandidateActions;
}

export interface JobDetail { job: Job; candidates: Candidate[] }

export interface Interview {
  id: number;
  round: number;
  interviewerId: number;
  interviewerName: string;
  scheduledAt: string;
  locationOrLink: string;
  status: InterviewStatusCode;
  result: InterviewResultCode | null;
  rating: number | null;
  feedback: string | null;
  conductedAt: string | null;
  actions: InterviewActions;
}

export interface MyInterview {
  interview: Interview;
  candidateId: number;
  candidateName: string;
  jobTitle: string;
  stage: CandidateStageCode;
  resumeUrl: string | null;
}

export interface Offer {
  id: number;
  candidateId: number;
  candidateName: string;
  jobTitle: string;
  designationId: number | null;
  designationTitle: string | null;
  offeredSalary: number;
  joiningDate: string;
  notes: string | null;
  status: OfferStatusCode;
  sentAt: string | null;
  linkExpiresAt: string | null;
  respondedAt: string | null;
  declineReason: string | null;
  createdAt: string;
  actions: OfferActions;
}

export interface CandidateNote {
  id: number;
  /** 1 note, 2 activity line. */
  kind: 1 | 2;
  authorName: string;
  body: string;
  createdAt: string;
}

export interface CandidateDetail { candidate: Candidate; interviews: Interview[]; offers: Offer[]; notes: CandidateNote[] }

/** After send/resend: the link to pass on (it is shown once; only its hash is stored). */
export interface OfferLink { candidate: CandidateDetail; link: string | null; linkExpiresAt: string | null }

export interface OfferLetter {
  companyName: string;
  candidateName: string;
  jobTitle: string;
  departmentName: string;
  designationTitle: string | null;
  offeredSalary: number;
  currency: string;
  joiningDate: string;
  location: string;
  employmentType: EmploymentTypeCode;
  notes: string | null;
  status: OfferStatusCode;
  sentAt: string | null;
  linkExpiresAt: string | null;
  respondedAt: string | null;
  canRespond: boolean;
}

export interface JobQuery { pageNumber: number; pageSize: number; status?: JobStatusCode; departmentId?: number; searchTerm?: string }
export interface CandidateQuery { pageNumber: number; pageSize: number; jobPostingId?: number; stage?: CandidateStageCode; activeOnly?: boolean; searchTerm?: string }
export interface OfferQuery { pageNumber: number; pageSize: number; status?: OfferStatusCode; searchTerm?: string }

export interface JobInput {
  departmentId: number;
  title: string;
  description: string;
  requirements: string;
  employmentType: EmploymentTypeCode;
  location: string;
  experienceYearsMin: number;
  experienceYearsMax: number;
  salaryMin: number | null;
  salaryMax: number | null;
  openings: number;
  closingDate: string | null;
}

export interface CandidateInput { firstName: string; lastName: string; email: string; phone: string | null; source: string | null; resumeUrl: string | null }
export interface InterviewInput { interviewerEmployeeId: number; scheduledAt: string; locationOrLink: string }
export interface FeedbackInput { result: InterviewResultCode; rating: number; feedback: string }
export interface OfferInput { designationId: number; offeredSalary: number; joiningDate: string; notes: string | null }
export interface HireInput {
  branchId: number;
  managerId: number | null;
  employmentType: EmploymentTypeCode | null;
  nationalId: string;
  dateOfBirth: string;
  gender: number;
  maritalStatus: number;
  address: string | null;
}

export type JobMove = 'publish' | 'hold' | 'close' | 'reopen';
export type CandidateMove = 'screen' | 'shortlist' | 'reject' | 'withdraw' | 'reconsider';
export type OfferMove = 'send' | 'resend' | 'withdraw';
