import useSWR, { useSWRConfig } from 'swr';
import { isUuid } from '@workora/shared/lib/ids';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { attendanceService as svc } from '../services/attendance.service';
import type { CorrectionQuery, DailyQuery } from '../types';

export function useDailyAttendance(q: DailyQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.dailyAttendance(company, q), () => svc.daily(q), { keepPreviousData: true });
}

/** Today's counts; refreshed every minute while the page is open. */
export function useLiveAttendance(enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.liveAttendance(company) : null, svc.live, { refreshInterval: 60_000 });
}

export function useAttendanceHistory(employeeId: string, start: string, end: string) {
  const company = useActiveCompanyUuid();
  return useSWR(isUuid(employeeId) ? keys.attendanceHistory(company, employeeId, start, end) : null, () => svc.history(employeeId, start, end));
}

export function useAttendanceSummary(employeeId: string, year: number, month: number) {
  const company = useActiveCompanyUuid();
  return useSWR(isUuid(employeeId) ? keys.attendanceSummary(company, employeeId, year, month) : null, () => svc.summary(employeeId, year, month));
}

export function useCorrections(q: CorrectionQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.corrections(company, q), () => svc.corrections(q), { keepPreviousData: true });
}

/** After any attendance write: refresh every attendance view and the dashboard of the active company. */
export function useRefreshAttendance() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && (String(key[2]).startsWith('attendance-') || key[2] === 'dashboard'));
}
