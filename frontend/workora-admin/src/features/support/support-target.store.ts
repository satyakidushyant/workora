import { create } from 'zustand';
import { createJSONStorage, persist } from 'zustand/middleware';

export interface SupportTarget {
  tenantUuid: string;
  tenantName: string;
  reason: string;
  /** The staff member chose to allow changes (sends X-Support-Write, FR-AC.5a); needs superadmin.tenant.write. */
  allowChanges?: boolean;
  /** Company whose employees are shown. Empty means the organization's default company. */
  companyUuid?: string;
}

interface SupportTargetState {
  targets: Record<string, SupportTarget>;
  open: (target: SupportTarget) => void;
  setCompany: (tenantUuid: string, companyUuid: string) => void;
  close: (tenantUuid: string) => void;
}

/**
 * Support reasons per organization, kept for this browser tab only (sessionStorage). The reason is sent with
 * every support request and written to the organization's support access log.
 */
export const useSupportTargets = create<SupportTargetState>()(
  persist(
    (set) => ({
      targets: {},
      open: (target) => set((s) => ({ targets: { ...s.targets, [target.tenantUuid]: target } })),
      setCompany: (tenantUuid, companyUuid) =>
        set((s) => {
          const current = s.targets[tenantUuid];
          return current ? { targets: { ...s.targets, [tenantUuid]: { ...current, companyUuid } } } : s;
        }),
      close: (tenantUuid) =>
        set((s) => {
          const next = { ...s.targets };
          delete next[tenantUuid];
          return { targets: next };
        }),
    }),
    { name: 'wka-support', storage: createJSONStorage(() => sessionStorage) },
  ),
);
