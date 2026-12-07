import useSWR from 'swr';
import { keys } from '@/lib/swr-keys';
import { platformService, type OrganizationQuery } from '../services/platform.service';

export const usePlatformMetrics = () => useSWR(keys.metrics(), platformService.metrics);
export const usePlans = () => useSWR(keys.plans(), platformService.plans);
export const usePlatformSettings = () => useSWR(keys.settings(), platformService.settings);
export const useOrganizations = (q: OrganizationQuery) =>
  useSWR(keys.organizations(q), () => platformService.organizations(q), { keepPreviousData: true });
export const useOrganization = (uuid: string) => useSWR(keys.organization(uuid), () => platformService.organization(uuid));
