import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { payrollService as svc } from '../services/payroll.service';
import type { PayrollRunQuery, SalaryComponentInput } from '../types';

export function usePayrollRuns(q: PayrollRunQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.payrollRuns(company, q), () => svc.runs(q), { keepPreviousData: true });
}

export function usePayrollRun(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(Number.isFinite(id) && id > 0 ? keys.payrollRun(company, id) : null, () => svc.run(id));
}

/** Pass false to skip loading (the list needs payroll.manage). */
export function useSalaryStructures(enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.salaryStructures(company) : null, () => svc.structures());
}

export function useSalaryHistory(employeeId: number | null) {
  const company = useActiveCompanyUuid();
  return useSWR(employeeId ? keys.salaryHistory(company, employeeId) : null, () => svc.salaryHistory(employeeId!));
}

export function useMyPayslips(year: number | null) {
  const company = useActiveCompanyUuid();
  return useSWR(year ? keys.myPayslips(company, year) : null, () => svc.myPayslips(year!));
}

/** After any payroll change: runs, structures, salaries and payslips. */
export function useRefreshPayroll() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company &&
    (String(key[2]).startsWith('payroll-') || key[2] === 'my-payslips'));
}

/** The server's example for a structure with formula lines; pass null to skip (no formula, or nothing to work out). */
export function useStructurePreview(basic: number, components: SalaryComponentInput[] | null) {
  const company = useActiveCompanyUuid();
  const lines = components ? JSON.stringify(components) : null;
  return useSWR(lines ? keys.structurePreview(company, basic, lines) : null, () => svc.previewStructure(basic, components ?? []),
    { keepPreviousData: true, shouldRetryOnError: false, revalidateOnFocus: false });
}
