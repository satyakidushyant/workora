import { api } from '@workora/shared/lib/axios';
import { unwrap } from '@workora/shared/lib/api-error';
import type { ApiResponse } from '@workora/shared/types/api';
import type { CompanySettings, CompanySettingValue } from '@workora/shared/types/settings';

const base = '/api/v1/settings';

/** The active company's settings. */
export const settingsService = {
  get: async () => unwrap(await api.get<ApiResponse<CompanySettings>>(base)),
  save: async (values: CompanySettingValue[]) => unwrap(await api.put<ApiResponse<CompanySettings>>(base, { values })),
};
