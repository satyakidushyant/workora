export type { TenantProfile } from '@workora/shared/types/tenant';

export type { SupportAccessLog } from '@workora/shared/components/support/support-log-columns';

export interface Company {
  /** The company's uuid (FR-AC.17). */
  id: string;
  name: string;
  code: string;
  email: string | null;
  phone: string | null;
  currency: string;
  isActive: boolean;
  createdAt: string;
}
