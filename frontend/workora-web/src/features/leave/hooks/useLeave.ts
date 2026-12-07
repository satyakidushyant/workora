import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { leaveService } from '../services/leave.service';
import type { EncashmentStatusCode, LeaveRequestQuery, LeaveStatusCode, LeaveYearPick } from '../types';

export function useLeaveRequests(q: LeaveRequestQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.leaveRequests(company, q), () => leaveService.requests(q), { keepPreviousData: true });
}

export function useMyLeaveRequests(q: { pageNumber: number; pageSize: number; status?: LeaveStatusCode }) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myLeaveRequests(company, q), () => leaveService.myRequests(q), { keepPreviousData: true });
}

/** An employee's balances in a leave year (0: the current one; a day: the one it falls in). */
export function useLeaveBalances(employeeId: number | null, pick: LeaveYearPick) {
  const company = useActiveCompanyUuid();
  return useSWR(employeeId ? keys.leaveBalances(company, employeeId, pick) : null, () => leaveService.balances(employeeId!, pick));
}

/** The caller's balances in a leave year (0: the current one; a day: the one it falls in); pass null to skip loading. */
export function useMyLeaveBalances(pick: LeaveYearPick | null) {
  const company = useActiveCompanyUuid();
  return useSWR(pick != null ? keys.myLeaveBalances(company, pick) : null, () => leaveService.myBalances(pick!));
}

export function useLeaveTypes() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.leaveTypes(company), () => leaveService.types());
}

export function useLeaveCalendar(start: string, end: string, includePending: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.leaveCalendar(company, start, end, includePending), () => leaveService.calendar(start, end, includePending), { keepPreviousData: true });
}

export function useLeaveEncashments(status?: EncashmentStatusCode) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.leaveEncashments(company, status), () => leaveService.encashments(status), { keepPreviousData: true });
}

/** What the caller can encash; pass false to skip loading. */
export function useEncashmentOptions(enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.leaveEncashmentOptions(company) : null, () => leaveService.encashmentOptions());
}

/** After any leave change: requests, balances, types and the calendar can all move together. */
export function useRefreshLeave() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('leave-'));
}
