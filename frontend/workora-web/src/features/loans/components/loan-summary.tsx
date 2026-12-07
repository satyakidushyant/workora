import { DefinitionList } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { formatDate } from '@workora/shared/lib/utils';
import { formatMoney } from '@/features/payroll/format';
import { closureLabel, repaidPercent } from '../format';
import { LoanType, type Loan } from '../types';

/** Amounts, progress and next instalment of a loan, and how it was closed early if it was. */
export function LoanSummary({ loan: l }: { loan: Loan }) {
  const live = l.status === 2 || l.status === 3;
  const closure = closureLabel(l);
  return (
    <div className="space-y-4">
      <DefinitionList items={[
        { label: 'Type', value: LoanType[l.loanType] },
        { label: 'Amount', value: <span className="tabular-nums">{formatMoney(l.principalAmount)}</span> },
        { label: 'Repay over', value: `${l.tenureMonths} month${l.tenureMonths === 1 ? '' : 's'} · ${formatMoney(l.monthlyEmi)} a month` },
        { label: 'Requested', value: formatDate(l.createdAt) },
        ...(live ? [
          { label: 'Paid out', value: formatDate(l.disbursementDate) },
          { label: 'Repaid', value: <span className="tabular-nums">{formatMoney(l.totalRepaid)} ({repaidPercent(l.principalAmount, l.totalRepaid)}%)</span> },
          { label: 'Outstanding', value: <span className="tabular-nums">{formatMoney(l.remainingBalance)}</span> },
        ] : []),
        ...(closure && l.closedOn ? [
          { label: `${closure} early`, value: <span className="tabular-nums">{formatMoney(l.settledAmount)} on {formatDate(l.closedOn)}</span> },
          { label: 'How it was settled', value: l.closureNote ?? '' },
        ] : []),
        ...(l.nextDueDate ? [{ label: 'Next instalment', value: `${formatMoney(l.nextDueAmount)} on ${formatDate(l.nextDueDate)}` }] : []),
        { label: 'Reason', value: l.reason },
      ]} />
      {l.rejectionReason && <Alert tone="danger" title="Rejected">{l.rejectionReason}</Alert>}
    </div>
  );
}
