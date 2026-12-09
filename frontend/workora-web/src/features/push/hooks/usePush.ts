import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { pushService as svc } from '../services/push.service';

export function usePushConfig() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.pushConfig(company), () => svc.config());
}

export function usePushDevices() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.pushDevices(company), () => svc.devices());
}
