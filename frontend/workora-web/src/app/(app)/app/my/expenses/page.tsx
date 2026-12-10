'use client';

import { Plus } from 'lucide-react';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Card, PageHeader, Stat } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Modal } from '@workora/shared/components/ui/modal';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { ExpenseDetails } from '@/features/expenses/components/expense-details';
import { ExpenseStatusBadge } from '@/features/expenses/components/expense-status';
import { SubmitExpenseModal } from '@/features/expenses/components/submit-expense-modal';
import { useMyExpenses } from '@/features/expenses/hooks/useExpenses';
import { ExpenseMessages } from '@/features/expenses/messages';
import { expensesService } from '@/features/expenses/services/expenses.service';
import { ExpenseCategory, type ExpenseClaim } from '@/features/expenses/types';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { formatMoney } from '@/features/payroll/format';

function MyExpenses() {
  const { data, error, isLoading, mutate } = useMyExpenses();
  const [submitting, setSubmitting] = useState(false);
  const [open, setOpen] = useState<ExpenseClaim | null>(null);
  const [withdrawing, setWithdrawing] = useState<ExpenseClaim | null>(null);
  const sum = (pred: (c: ExpenseClaim) => boolean) => (data ?? []).filter(pred).reduce((t, c) => t + c.amount, 0);

  const columns: Column<ExpenseClaim>[] = [
    { key: 'date', header: 'Date', cell: (c) => formatDate(c.expenseDate) },
    { key: 'cat', header: 'Category', cell: (c) => ExpenseCategory[c.category] },
    { key: 'desc', header: 'For', cell: (c) => <span className="line-clamp-1 max-w-xs">{c.description}</span> },
    { key: 'amount', header: 'Amount', className: 'text-right', cell: (c) => <span className="tabular-nums">{formatMoney(c.amount)}</span> },
    { key: 'status', header: 'Status', cell: (c) => <ExpenseStatusBadge status={c.status} /> },
  ];

  return (
    <>
      <PageHeader title="My expenses" description="Claim work expenses. Approved claims are paid with your salary."
        actions={<Button onClick={() => setSubmitting(true)}><Plus className="h-4 w-4" aria-hidden /> Claim an expense</Button>} />
      {data && data.length > 0 && (
        <div className="mb-6 grid gap-4 sm:grid-cols-3">
          <Stat label="Waiting for approval" value={formatMoney(sum((c) => c.status === 1 || c.status === 2))} />
          <Stat label="To be paid with payroll" value={formatMoney(sum((c) => c.status === 3))} />
          <Stat label="Paid" value={formatMoney(sum((c) => c.status === 4))} />
        </div>
      )}
      <Card>
        <DataTable
          columns={columns}
          rows={data}
          rowKey={(c) => String(c.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={setOpen}
          empty={<EmptyState title="No claims" description="Claims you submit appear here." />}
        />
      </Card>
      <SubmitExpenseModal open={submitting} onOpenChange={setSubmitting} />
      <ConfirmModal
        open={!!withdrawing}
        onOpenChange={(v) => !v && setWithdrawing(null)}
        title="Withdraw this claim?"
        description={withdrawing ? `${formatMoney(withdrawing.amount)} for "${withdrawing.description}". Approvers no longer see it. To claim it again, submit a new claim.` : undefined}
        confirmLabel="Withdraw claim"
        danger
        onConfirm={async () => {
          try {
            await expensesService.withdraw(withdrawing!.id);
            toast.success(ExpenseMessages.ClaimWithdrawn);
            await mutate();
          } catch (e) {
            toast.error(ApiError.from(e).message);
            throw e;
          }
        }}
      />
      <Modal open={!!open} onOpenChange={(v) => !v && setOpen(null)} title={open ? `Claim #${open.id}` : ''}
        description={open ? <ExpenseStatusBadge status={open.status} /> : undefined}
        footer={open && (open.status === 1 || open.status === 2)
          ? <Button variant="secondary" onClick={() => { setWithdrawing(open); setOpen(null); }}>Withdraw claim</Button>
          : undefined}>
        {open && <ExpenseDetails claim={open} />}
      </Modal>
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Expenses}>
      <RequirePermission permission={Permissions.ExpensesSubmit}>
        {linked ? <MyExpenses /> : <><PageHeader title="My expenses" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
