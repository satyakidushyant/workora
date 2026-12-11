import useSWR, { useSWRConfig } from 'swr';
import { useSessionStore } from '@workora/shared/store/session.store';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { myService } from '../services/my.service';

/** True when the signed-in user has an employee record in the active company. */
export function useIsEmployee() {
  return useSessionStore((s) => s.me?.employeeId != null);
}

/** Today's record; refreshed every minute so the card follows the clock. */
export function useMyToday(enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myToday(company) : null, myService.today, { refreshInterval: 60_000 });
}

/** What the company asks for with a check-in: location and selfie. */
export function useCheckInOptions(enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myCheckInOptions(company) : null, myService.checkInOptions);
}

export function useMyAttendance(enabled: boolean, start: string, end: string) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myAttendance(company, start, end) : null, () => myService.attendance(start, end));
}

export function useMyAttendanceCalendar(enabled: boolean, year: number, month: number) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myAttendanceCalendar(company, year, month) : null, () => myService.calendar(year, month));
}

export function useMyAttendanceSummary(enabled: boolean, year: number, month: number) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myAttendanceSummary(company, year, month) : null, () => myService.summary(year, month));
}

export function useMyCorrections(enabled: boolean, q: { pageNumber: number; pageSize: number }) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myCorrections(company, q) : null, () => myService.corrections(q), { keepPreviousData: true });
}

export function useMyProfile(enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myProfile(company) : null, myService.profile);
}

/** After a check-in, check-out or correction: refresh the self-service views and the HR attendance views. */
export function useRefreshMine() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () =>
    mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && (String(key[2]).startsWith('my-') || String(key[2]).startsWith('attendance-') || key[2] === 'dashboard'));
}
