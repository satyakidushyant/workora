import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { payrollApprovalService as svc } from '../services/payroll-approval.service';

/** The active company's approval levels and the roles a level may use. */
export function useApprovalSetup() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.payrollApprovalLevels(company), () => svc.setup());
}

/** Where a run stands in the chain; payroll changes refresh it (the key starts with payroll-). */
export function useRunApprovals(id: string | null) {
  const company = useActiveCompanyUuid();
  return useSWR(id ? keys.payrollRunApprovals(company, id) : null, () => svc.run(id!));
}
