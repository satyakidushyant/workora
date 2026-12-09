import useSWR from 'swr';
import { keys } from '@/lib/swr-keys';
import { staffService as svc } from '../services/staff.service';
import type { StaffQuery } from '../types';

export const useStaff = (q: StaffQuery) => useSWR(keys.staff(q), () => svc.list(q), { keepPreviousData: true });
