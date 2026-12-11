import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { PaymentStatusCode, PayrollStatusCode } from '@/features/payroll/types';
import type { MyPeople } from '../people';

/** The latest payroll run of a company that was not cancelled. */
export interface PayrollStanding { year: number; month: number; status: PayrollStatusCode }

/** Requests waiting for a decision, by kind. */
export interface PendingApprovals { leave: number; expenses: number; loans: number; overtime: number; corrections: number; declarations: number; total: number }

/** The active company's figures (FR-AC.11). */
export interface CompanyKpis {
  companyName: string;
  headcount: number;
  presentToday: number;
  onLeaveToday: number;
  attendanceRate: number | null;
  payroll: PayrollStanding | null;
  pending: PendingApprovals;
  openJobs: number;
  openings: number;
}

/** One company in the owner's organization summary. */
export interface CompanyRow {
  uuid: string;
  name: string;
  isActive: boolean;
  isCurrent: boolean;
  headcount: number;
  presentToday: number;
  attendanceRate: number | null;
  pendingApprovals: number;
  payroll: PayrollStanding | null;
}

/** The whole organization, for its owner. */
export interface OrganizationSummary {
  seatsUsed: number;
  seatLimit: number | null;
  companiesUsed: number;
  companyLimit: number | null;
  headcount: number;
  presentToday: number;
  pendingApprovals: number;
  companies: CompanyRow[];
}

export interface DashboardOverview { company: CompanyKpis; organization: OrganizationSummary | null }

/** The caller's latest payslip of an approved or disbursed run. */
export interface MyLatestPayslip { id: number; year: number; month: number; grossPay: number; deductions: number; netPay: number; paymentStatus: PaymentStatusCode }

/** The employee dashboard: latest payslip and the caller's own requests still waiting. */
export interface MyDashboard { latestPayslip: MyLatestPayslip | null; pending: PendingApprovals }

export const dashboardService = {
  overview: async () => unwrap(await api.get<ApiResponse<DashboardOverview>>('/api/v1/dashboard/overview')),
  mine: async () => unwrap(await api.get<ApiResponse<MyDashboard>>('/api/v1/dashboard/me')),
  people: async () => unwrap(await api.get<ApiResponse<MyPeople>>('/api/v1/dashboard/me/people')),
};
