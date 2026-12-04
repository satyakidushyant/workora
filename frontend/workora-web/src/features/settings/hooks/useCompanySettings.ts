import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { settingsService as svc } from '../services/settings.service';

export function useCompanySettings() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.companySettings(company), () => svc.get());
}
