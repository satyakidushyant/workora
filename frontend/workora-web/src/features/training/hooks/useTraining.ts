import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { trainingService as svc } from '../services/training.service';
import type { TrainingProgramQuery } from '../types';

export function useTrainingPrograms(q: TrainingProgramQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.trainingPrograms(company, q), () => svc.list(q), { keepPreviousData: true });
}

export function useTrainingProgram(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.trainingProgram(company, id), () => svc.get(id));
}

export function useTrainingNominees(id: number, search: string, enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.trainingNominees(company, id, search) : null, () => svc.nominees(id, search), { keepPreviousData: true });
}

export function useEmployeeTraining(employeeId: number, enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.employeeTraining(company, employeeId) : null, () => svc.forEmployee(employeeId));
}

export function useMyTraining(enabled: boolean) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.myTraining(company) : null, () => svc.mine());
}

/** After any training change. */
export function useRefreshTraining() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('trn'));
}
