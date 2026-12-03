import { create } from 'zustand';
import type { Me } from '../types/me';

export type SessionStatus = 'idle' | 'loading' | 'ready' | 'signed-out';

interface SessionState {
  /** Access token: memory only, never persisted (Comprehensive Docs §5.1). */
  accessToken: string | null;
  me: Me | null;
  status: SessionStatus;
  /** Set when a write is refused with 402 SUBSCRIPTION_EXPIRED. */
  readOnlyNotice: boolean;
  setSession: (token: string, me: Me) => void;
  setToken: (token: string) => void;
  setMe: (me: Me) => void;
  setStatus: (status: SessionStatus) => void;
  setReadOnlyNotice: (value: boolean) => void;
  clear: () => void;
}

export const useSessionStore = create<SessionState>((set) => ({
  accessToken: null,
  me: null,
  status: 'idle',
  readOnlyNotice: false,
  setSession: (accessToken, me) => set({ accessToken, me, status: 'ready' }),
  setToken: (accessToken) => set({ accessToken }),
  setMe: (me) => set({ me }),
  setStatus: (status) => set({ status }),
  setReadOnlyNotice: (readOnlyNotice) => set({ readOnlyNotice }),
  clear: () => set({ accessToken: null, me: null, status: 'signed-out', readOnlyNotice: false }),
}));
