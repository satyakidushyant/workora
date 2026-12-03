import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { tasksService as svc } from '../services/tasks.service';
import type { TaskQuery } from '../types';

export function useTeamTasks(q: TaskQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.tasks(company, q), () => svc.list(q), { keepPreviousData: true });
}

export function useMyTasks(view: 'assigned' | 'created') {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myTasks(company, view), () => svc.mine(view));
}

export function useTask(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.task(company, id), () => svc.get(id));
}

/** After any task change. */
export function useRefreshTasks() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('task'));
}
