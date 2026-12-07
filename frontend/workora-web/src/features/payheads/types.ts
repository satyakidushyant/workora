import type { CalculationTypeCode, ComponentTypeCode } from '@/features/payroll/types';

/** The kind of pay a payhead stands for (backend PayheadCategory). */
export const PayheadCategory = { 1: 'Fixed', 2: 'Variable', 3: 'Reimbursement', 4: 'Statutory' } as const;
export type PayheadCategoryCode = keyof typeof PayheadCategory;

export interface Payhead {
  id: number;
  code: string;
  name: string;
  type: ComponentTypeCode;
  category: PayheadCategoryCode;
  calculationType: CalculationTypeCode;
  defaultValue: number;
  isTaxable: boolean;
  isActive: boolean;
  isStatutory: boolean;
  usedIn: number;
  canChangeCode: boolean;
  canDelete: boolean;
  /** The formula, when worked out by one (calculationType 4). */
  formula: string | null;
  /** Counts towards PF (EPF) wages; earnings only. */
  isPfWage: boolean;
  /** Counts towards ESI wages; earnings only. */
  isEsiWage: boolean;
}

export interface PayheadList {
  items: Payhead[];
  canManage: boolean;
  missingDefaults: number;
}

export interface PayheadInput {
  code: string;
  name: string;
  type: ComponentTypeCode;
  category: PayheadCategoryCode;
  calculationType: CalculationTypeCode;
  defaultValue: number;
  isTaxable: boolean;
  formula: string | null;
  isPfWage: boolean;
  isEsiWage: boolean;
}
