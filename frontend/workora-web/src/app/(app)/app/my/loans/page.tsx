'use client';

import { Plus } from 'lucide-react';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { ApplyLoanModal } from '@/features/loans/components/apply-loan-modal';
import { LoanSchedule } from '@/features/loans/components/loan-schedule';
import { LoanStatusBadge } from '@/features/loans/components/loan-status';
import { LoanSummary } from '@/features/loans/components/loan-summary';
import { useMyLoans } from '@/features/loans/hooks/useLoans';
import { LoanMessages } from '@/features/loans/messages';
import { loansService } from '@/features/loans/services/loans.service';
import { isAwaitingDecision, LoanType, type Loan } from '@/features/loans/types';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { formatMoney } from '@/features/payroll/format';

function MyLoans() {
  const { data, error, mutate } = useMyLoans();
  const [applying, setApplying] = useState(false);
  const [withdrawing, setWithdrawing] = useState<Loan | null>(null);
  const hasPending = data?.some((l) => isAwaitingDecision(l.status)) ?? false;

  return (
    <>
      <PageHeader title="My loans" description="Ask for a loan or salary advance and follow its repayment."
        actions={<Button onClick={() => setApplying(true)} disabled={!data || hasPending} title={hasPending ? 'You already have a request waiting for review' : undefined}>
          <Plus className="h-4 w-4" aria-hidden /> Ask for a loan
        </Button>} />
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : !data ? <Skeleton className="h-64" /> :
        data.length === 0 ? <Card><EmptyState title="No loans" description="Requests you make appear here." /></Card> : (
          <div className="space-y-6">
            {data.map((l) => (
              <Card key={l.id}>
                <CardHeader
                  title={<span className="flex items-center gap-2">{LoanType[l.loanType]} · {formatMoney(l.principalAmount)} <LoanStatusBadge status={l.status} /></span>}
                  description={`Requested ${formatDate(l.createdAt)}`}
                  actions={isAwaitingDecision(l.status) ? <Button size="sm" variant="secondary" onClick={() => setWithdrawing(l)}>Withdraw request</Button> : undefined} />
                <CardBody className="grid gap-6 lg:grid-cols-2">
                  <LoanSummary loan={l} />
                  {l.schedule.length > 0 && <LoanSchedule schedule={l.schedule} />}
                </CardBody>
              </Card>
            ))}
          </div>
        )}
      <ApplyLoanModal open={applying} onOpenChange={setApplying} />
      <ConfirmModal
        open={!!withdrawing}
        onOpenChange={(v) => !v && setWithdrawing(null)}
        title="Withdraw this loan request?"
        description={withdrawing ? `${LoanType[withdrawing.loanType]} of ${formatMoney(withdrawing.principalAmount)}. It is no longer reviewed, and you can ask for a new loan.` : undefined}
        confirmLabel="Withdraw request"
        danger
        onConfirm={async () => {
          try {
            await loansService.withdraw(withdrawing!.id);
            toast.success(LoanMessages.LoanRequestWithdrawn);
            await mutate();
          } catch (e) {
            toast.error(ApiError.from(e).message);
            throw e;
          }
        }}
      />
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Loans}>
      <RequirePermission permission={Permissions.LoansApply}>
        {linked ? <MyLoans /> : <><PageHeader title="My loans" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
