import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { orgChartService as svc } from '../services/org-chart.service';

export function useOrgChart(allCompanies: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.orgChart(company, allCompanies), () => svc.get(allCompanies), { keepPreviousData: true });
}
