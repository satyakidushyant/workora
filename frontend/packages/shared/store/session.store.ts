import { create } from 'zustand';
import type { Me } from '../types/me';

/** The organization a Workora staff member has open in the portal (FR-AC.5); null outside support mode. */
export interface SupportSession {
  tenantUuid: string;
  tenantName: string;
  reason: string;
  allowChanges: boolean;
  companyUuid: string | null;
}

export type SessionStatus = 'idle' | 'loading' | 'ready' | 'signed-out';

interface SessionState {
  /** Access token: memory only, never persisted (Comprehensive Docs §5.1). */
  accessToken: string | null;
  me: Me | null;
  status: SessionStatus;
  /** Set when a write is refused with 402 SUBSCRIPTION_EXPIRED. */
  readOnlyNotice: boolean;
  /** Portal support session; sent as X-Tenant-Id, X-Support-Reason and X-Company-Id on every API call. */
  support: SupportSession | null;
  setSession: (token: string, me: Me) => void;
  setToken: (token: string) => void;
  setMe: (me: Me) => void;
  setStatus: (status: SessionStatus) => void;
  setReadOnlyNotice: (value: boolean) => void;
  setSupport: (support: SupportSession | null) => void;
  clear: () => void;
}

export const useSessionStore = create<SessionState>((set) => ({
  accessToken: null,
  me: null,
  status: 'idle',
  readOnlyNotice: false,
  support: null,
  setSession: (accessToken, me) => set({ accessToken, me, status: 'ready' }),
  setToken: (accessToken) => set({ accessToken }),
  setMe: (me) => set({ me }),
  setStatus: (status) => set({ status }),
  setReadOnlyNotice: (readOnlyNotice) => set({ readOnlyNotice }),
  setSupport: (support) => set({ support }),
  clear: () => set({ accessToken: null, me: null, status: 'signed-out', readOnlyNotice: false, support: null }),
}));
