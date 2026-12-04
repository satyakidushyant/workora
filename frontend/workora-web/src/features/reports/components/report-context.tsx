'use client';

import { createContext, useContext, type ReactNode } from 'react';
import type { ReportOptions } from '../types';

interface ReportsState {
  options: ReportOptions;
  /** Every company of the caller instead of the active one. */
  allCompanies: boolean;
  setAllCompanies: (value: boolean) => void;
}

const Context = createContext<ReportsState | null>(null);

export function ReportsProvider({ value, children }: { value: ReportsState; children: ReactNode }) {
  return <Context.Provider value={value}>{children}</Context.Provider>;
}

/** What the caller may see, and whether they combine their companies; set by the Reports layout. */
export function useReports(): ReportsState {
  const state = useContext(Context);
  if (!state) throw new Error('useReports must be used inside the Reports layout.');
  return state;
}
