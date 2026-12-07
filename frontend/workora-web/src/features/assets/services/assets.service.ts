import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { AssetDetail, AssetInput, AssetPage, AssetQuery, AssetRepairLog, AssetRepairQuery, MyAsset, RepairedInput, SendToRepairInput } from '../types';

const base = '/api/v1/assets';
const silent = { silent: true };
const clean = (v: AssetInput) => ({
  ...v,
  serialNumber: v.serialNumber || null,
  purchaseCost: v.purchaseCost ?? null,
  purchaseDate: v.purchaseDate || null,
  notes: v.notes || null,
});

/** Assets of the active company. */
export const assetsService = {
  list: async (q: AssetQuery) => unwrap(await api.get<ApiResponse<AssetPage>>(base, { params: q })),
  get: async (id: number) => unwrap(await api.get<ApiResponse<AssetDetail>>(`${base}/${id}`)),
  categories: async () => unwrap(await api.get<ApiResponse<string[]>>(`${base}/categories`)),
  mine: async () => unwrap(await api.get<ApiResponse<MyAsset[]>>(`${base}/me`)),
  create: async (v: AssetInput) => unwrap(await api.post<ApiResponse<AssetDetail>>(base, clean(v), silent)),
  update: async (id: number, v: AssetInput) => unwrap(await api.put<ApiResponse<AssetDetail>>(`${base}/${id}`, clean(v), silent)),
  assign: async (id: number, v: { employeeId: number; assignedDate: string; notes?: string }) =>
    unwrap(await api.post<ApiResponse<AssetDetail>>(`${base}/${id}/assign`, { ...v, notes: v.notes || null }, silent)),
  takeBack: async (id: number, v: { returnedDate: string; condition?: string; needsRepair: boolean }) =>
    unwrap(await api.post<ApiResponse<AssetDetail>>(`${base}/${id}/return`, { ...v, condition: v.condition || null }, silent)),
  sendToRepair: async (id: number, v: SendToRepairInput) =>
    unwrap(await api.post<ApiResponse<AssetDetail>>(`${base}/${id}/repair`, { ...v, vendor: v.vendor || null }, silent)),
  repaired: async (id: number, v: RepairedInput) =>
    unwrap(await api.post<ApiResponse<AssetDetail>>(`${base}/${id}/repaired`,
      { ...v, vendor: v.vendor || null, cost: v.cost ?? null, notes: v.notes || null }, silent)),
  retire: async (id: number) => unwrap(await api.post<ApiResponse<AssetDetail>>(`${base}/${id}/retire`, null, silent)),
  repairs: async (q: AssetRepairQuery) => unwrap(await api.get<ApiResponse<AssetRepairLog>>(`${base}/repairs`, { params: q })),
};
