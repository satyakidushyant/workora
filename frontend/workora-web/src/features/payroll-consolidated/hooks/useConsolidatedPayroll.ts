import useSWR from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { consolidatedPayrollService as svc } from '../services/consolidated-payroll.service';
import type { ConsolidatedPayrollQuery } from '../types';

/** Pass null to wait (the chosen months cannot be shown). */
export function useConsolidatedPayroll(q: ConsolidatedPayrollQuery | null) {
  const company = useActiveCompanyUuid();
  return useSWR(q ? keys.payrollConsolidated(company, q) : null, () => svc.get(q!), { keepPreviousData: true });
}
