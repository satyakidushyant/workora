import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { payheadsService as svc } from '../services/payheads.service';

/** The active company's payheads. The key starts with 'payroll-', so a payroll refresh reloads it too. Pass false to skip loading. */
export function usePayheads(enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.payheads(company) : null, () => svc.list());
}
