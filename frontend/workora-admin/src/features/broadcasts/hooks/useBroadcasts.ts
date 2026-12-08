import useSWR from 'swr';
import { keys } from '@/lib/swr-keys';
import { broadcastService as svc } from '../services/broadcast.service';

export const useBroadcasts = (page: number, pageSize: number) =>
  useSWR(keys.broadcasts(page, pageSize), () => svc.list(page, pageSize), { keepPreviousData: true });

/** Whom the notice would reach; waits while nothing is chosen. */
export function useBroadcastAudience(all: boolean, uuids: string[]) {
  const ready = all || uuids.length > 0;
  const sorted = [...uuids].sort();
  return useSWR(ready ? keys.broadcastAudience(all, sorted) : null, () => svc.audience(all, sorted));
}
