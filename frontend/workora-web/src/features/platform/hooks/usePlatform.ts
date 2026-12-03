import useSWR from 'swr';
import { keys } from '@/lib/swr-keys';
import { platformService, type OrganizationQuery } from '../services/platform.service';

export const usePlatformMetrics = () => useSWR(keys.platform.metrics(), platformService.metrics);
export const usePlans = () => useSWR(keys.platform.plans(), platformService.plans);
export const useOrganizations = (q: OrganizationQuery) =>
  useSWR(keys.platform.organizations(q), () => platformService.organizations(q), { keepPreviousData: true });
export const useOrganization = (uuid: string) => useSWR(keys.platform.organization(uuid), () => platformService.organization(uuid));
