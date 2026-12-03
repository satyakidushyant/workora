export type { TenantProfile } from '@workora/shared/types/tenant';

export type { SupportAccessLog } from '@workora/shared/components/support/support-log-columns';

export interface Company {
  id: number;
  uuid: string;
  name: string;
  code: string;
  email: string | null;
  phone: string | null;
  currency: string;
  isActive: boolean;
  createdAt: string;
}
