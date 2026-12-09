import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { attendanceDevicesService as svc } from '../services/attendance-devices.service';
import type { PunchQuery } from '../types';

export function useAttendanceDevices() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.attendanceDevices(company), () => svc.list());
}

export function useAttendancePunches(q: PunchQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.attendancePunches(company, q), () => svc.punches(q), { keepPreviousData: true });
}

/** After a device change: refresh the device list and the punch log of the active company. */
export function useRefreshDevices() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('attendance-dev'));
}
