import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { cleanQuery } from '../format';
import { reportService as svc } from '../services/report.service';
import type { AttendanceReport, AttritionReport, HeadcountReport, LeaveReport, PayrollReport, ReportKind, ReportQuery } from '../types';

export function useReportOptions() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.reportOptions(company), () => svc.options());
}

interface ReportData {
  headcount: HeadcountReport;
  attrition: AttritionReport;
  leave: LeaveReport;
  attendance: AttendanceReport;
  payroll: PayrollReport;
}

const reader: { [K in ReportKind]: (q: ReportQuery) => Promise<ReportData[K]> } = {
  headcount: svc.headcount, attrition: svc.attrition, leave: svc.leave, attendance: svc.attendance, payroll: svc.payroll,
};

/** One report; `enabled` is false until the caller knows they may see it. */
export function useReport<K extends ReportKind>(kind: K, q: ReportQuery, enabled = true) {
  const company = useActiveCompanyUuid();
  const query = cleanQuery(q);
  return useSWR<ReportData[K]>(enabled ? keys.report(company, kind, query) : null, () => reader[kind](query), { keepPreviousData: true });
}
