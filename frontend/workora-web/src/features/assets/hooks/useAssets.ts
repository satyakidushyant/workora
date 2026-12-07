import useSWR, { useSWRConfig } from 'swr';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { keys } from '@/lib/swr-keys';
import { assetsService as svc } from '../services/assets.service';
import type { AssetQuery, AssetRepairQuery } from '../types';

export function useAssets(q: AssetQuery, enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.assets(company, q) : null, () => svc.list(q), { keepPreviousData: true });
}

export function useAsset(id: number) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.asset(company, id), () => svc.get(id));
}

export function useAssetCategories(enabled = true) {
  const company = useActiveCompanyUuid();
  return useSWR(enabled ? keys.assetCategories(company) : null, () => svc.categories());
}

export function useMyAssets() {
  const company = useActiveCompanyUuid();
  return useSWR(keys.myAssets(company), () => svc.mine());
}

/** The company's repair log. */
export function useAssetRepairs(q: AssetRepairQuery) {
  const company = useActiveCompanyUuid();
  return useSWR(keys.assetRepairs(company, q), () => svc.repairs(q), { keepPreviousData: true });
}

/** After any asset change. */
export function useRefreshAssets() {
  const company = useActiveCompanyUuid();
  const { mutate } = useSWRConfig();
  return () => mutate((key) => Array.isArray(key) && key[0] === 'c' && key[1] === company && String(key[2]).startsWith('asset'));
}
