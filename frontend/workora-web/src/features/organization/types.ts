export type { TenantProfile } from '@/features/platform/types';

export interface SupportAccessLog {
  action: string;
  actorEmail: string | null;
  details: string | null;
  ipAddress: string | null;
  timestamp: string;
}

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
