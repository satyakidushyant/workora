import { DefinitionList } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { formatDate } from '@workora/shared/lib/utils';
import { formatMoney } from '@/features/payroll/format';
import { expenseStage } from '../format';
import { ExpenseCategory, type ExpenseClaim } from '../types';
import { ReceiptButton } from './receipt-button';

export function ExpenseDetails({ claim: c }: { claim: ExpenseClaim }) {
  return (
    <div className="space-y-4">
      <DefinitionList items={[
        { label: 'Amount', value: <span className="tabular-nums">{formatMoney(c.amount)}</span> },
        { label: 'Category', value: ExpenseCategory[c.category] },
        { label: 'Date', value: formatDate(c.expenseDate) },
        ...(c.merchantName ? [{ label: 'Merchant', value: c.merchantName }] : []),
        { label: 'For', value: c.description },
        { label: 'Submitted', value: formatDate(c.createdAt) },
        ...(c.managerApprovedAt ? [{ label: 'Manager approved', value: formatDate(c.managerApprovedAt) }] : []),
        ...(c.financeApprovedAt ? [{ label: 'Finance approved', value: formatDate(c.financeApprovedAt) }] : []),
        { label: 'Where it is', value: expenseStage(c.status) },
        { label: 'Receipt', value: <ReceiptButton claim={c} /> },
      ]} />
      {c.rejectionReason && <Alert tone="danger" title="Rejected">{c.rejectionReason}</Alert>}
    </div>
  );
}
