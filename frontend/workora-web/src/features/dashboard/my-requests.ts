import { ModuleCodes } from '@workora/shared/constants/modules';
import type { PendingApprovals } from './services/dashboard.service';

export type PendingKind = keyof Omit<PendingApprovals, 'total'>;

/** The caller's own request kinds, where each is listed, and the module that must be on for it to show. */
export const MY_REQUESTS: { key: PendingKind; label: string; href: string; module: string }[] = [
  { key: 'leave', label: 'Leave requests', href: '/app/leave/my', module: ModuleCodes.LeaveManagement },
  { key: 'expenses', label: 'Expense claims', href: '/app/my/expenses', module: ModuleCodes.Expenses },
  { key: 'loans', label: 'Loan requests', href: '/app/my/loans', module: ModuleCodes.Loans },
  { key: 'overtime', label: 'Overtime requests', href: '/app/my/overtime', module: ModuleCodes.Overtime },
  { key: 'corrections', label: 'Attendance corrections', href: '/app/my/attendance', module: ModuleCodes.Regularization },
  { key: 'declarations', label: 'Tax declaration', href: '/app/my/tax', module: ModuleCodes.Compliance },
];

/** The request kinds to show: those whose module is on, plus any with something waiting whatever the module. */
export function visibleRequests(pending: PendingApprovals, hasModule: (code: string) => boolean) {
  return MY_REQUESTS.filter((r) => hasModule(r.module) || pending[r.key] > 0);
}
