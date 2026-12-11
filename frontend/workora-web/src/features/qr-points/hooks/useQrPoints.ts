import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { qrPointsService as svc } from '../services/qr-points.service';

export function useQrPoints() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.qrPoints(company), () => svc.list());
}

export function useRefreshQrPoints() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate(keys.qrPoints(company));
}
