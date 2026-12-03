import useSWR from 'swr';
import { useTenantUuid } from '@/hooks/useTenantUuid';
import { keys } from '@/lib/swr-keys';
import { rolesService } from '../services/roles.service';

export function useRoles() {
  const tenant = useTenantUuid();
  return useSWR(keys.roles(tenant), rolesService.list);
}

export function useRole(id: number) {
  const tenant = useTenantUuid();
  return useSWR(Number.isFinite(id) ? keys.role(tenant, id) : null, () => rolesService.get(id));
}

export function usePermissionCatalog(enabled = true) {
  const tenant = useTenantUuid();
  return useSWR(enabled ? keys.permissions(tenant) : null, rolesService.permissions);
}
