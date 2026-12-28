import useSWR from 'swr';
import { isUuid } from '@workora/shared/lib/ids';
import { useTenantUuid } from '@/hooks/useTenantUuid';
import { keys } from '@/lib/swr-keys';
import { usersService } from '../services/users.service';
import type { UserQuery } from '../types';

export function useUsers(q: UserQuery) {
  const tenant = useTenantUuid();
  return useSWR(keys.users(tenant, q), () => usersService.list(q), { keepPreviousData: true });
}

export function useUser(id: string) {
  const tenant = useTenantUuid();
  return useSWR(isUuid(id) ? keys.user(tenant, id) : null, () => usersService.get(id));
}

export function useUserCompanyAccess(id: string) {
  const tenant = useTenantUuid();
  return useSWR(isUuid(id) ? keys.userCompanies(tenant, id) : null, () => usersService.companyAccess(id));
}
