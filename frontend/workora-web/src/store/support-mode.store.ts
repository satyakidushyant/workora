import { create } from 'zustand';
import { createJSONStorage, persist } from 'zustand/middleware';

export interface SupportTarget {
  tenantUuid: string;
  tenantName: string;
  companyUuid?: string;
  reason: string;
}

interface SupportModeState {
  active: boolean;
  target: SupportTarget | null;
  enter: (target: SupportTarget) => void;
  setCompany: (companyUuid: string | undefined) => void;
  exit: () => void;
}

/** Platform support mode. Lives in sessionStorage only: gone when the tab closes (Comprehensive Docs §6.3, §14). */
export const useSupportModeStore = create<SupportModeState>()(
  persist(
    (set) => ({
      active: false,
      target: null,
      enter: (target) => set({ active: true, target }),
      setCompany: (companyUuid) => set((s) => (s.target ? { target: { ...s.target, companyUuid } } : s)),
      exit: () => set({ active: false, target: null }),
    }),
    {
      name: 'wk_support',
      storage: createJSONStorage(() => (typeof window === 'undefined' ? undefinedStorage : window.sessionStorage)),
    },
  ),
);

const undefinedStorage: Storage = {
  length: 0,
  clear: () => {},
  getItem: () => null,
  key: () => null,
  removeItem: () => {},
  setItem: () => {},
};
