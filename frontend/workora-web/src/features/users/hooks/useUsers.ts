import useSWR from 'swr';
import { useTenantUuid } from '@/hooks/useTenantUuid';
import { keys } from '@/lib/swr-keys';
import { usersService } from '../services/users.service';
import type { UserQuery } from '../types';

export function useUsers(q: UserQuery) {
  const tenant = useTenantUuid();
  return useSWR(keys.users(tenant, q), () => usersService.list(q), { keepPreviousData: true });
}

export function useUser(id: number) {
  const tenant = useTenantUuid();
  return useSWR(Number.isFinite(id) ? keys.user(tenant, id) : null, () => usersService.get(id));
}

export function useUserCompanyAccess(id: number) {
  const tenant = useTenantUuid();
  return useSWR(Number.isFinite(id) ? keys.userCompanies(tenant, id) : null, () => usersService.companyAccess(id));
}
