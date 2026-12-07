import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { complianceService as svc } from '../services/compliance.service';
import type { DeclarationQuery } from '../types';

export function useStatutoryReport(month: number, year: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.statutoryReport(company, year, month), () => svc.report(month, year), { keepPreviousData: true });
}

export function useDeclarations(q: DeclarationQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.taxDeclarations(company, q), () => svc.declarations(q), { keepPreviousData: true });
}

export function useMyDeclaration(financialYear: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myTaxDeclaration(company, financialYear), () => svc.myDeclaration(financialYear));
}

/** 'mine' for the signed-in employee's own statement; null to load nothing. */
export function useTdsStatement(employeeId: number | null | 'mine', financialYear: number) {
  const company = useActiveCompanyUuid();
  return useSWR(
    employeeId ? keys.tdsStatement(company, employeeId, financialYear) : null,
    () => (employeeId === 'mine' ? svc.myTdsStatement(financialYear) : svc.tdsStatement(employeeId as number, financialYear)),
  );
}

export function useGratuityReport(asOf: string) {
  const company = useActiveCompanyUuid();
  return useSWR(asOf ? keys.gratuityReport(company, asOf) : null, () => svc.gratuity(asOf), { keepPreviousData: true });
}

/** null rate loads nothing (the rate typed is out of range). */
export function useBonusReport(financialYear: number, rate: number | null) {
  const company = useActiveCompanyUuid();
  return useSWR(rate != null ? keys.bonusReport(company, financialYear, rate) : null, () => svc.bonus(financialYear, rate as number), { keepPreviousData: true });
}

/** After a declaration or statutory number changes. */
export function useRefreshCompliance() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('compliance-'));
}
