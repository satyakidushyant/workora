'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { LoanReviewModal } from '@/features/loans/components/loan-review-modal';
import { LoanStatusBadge } from '@/features/loans/components/loan-status';
import { useLoans } from '@/features/loans/hooks/useLoans';
import { LoanStatus, LoanStatusOrder, LoanType, type Loan, type LoanStatusCode } from '@/features/loans/types';
import { formatMoney } from '@/features/payroll/format';

const PAGE_SIZE = 20;

function Loans() {
  const canApprove = useHasPermission(Permissions.LoansApprove);
  const canReview = useHasPermission(Permissions.LoansReview);
  // Open on the requests waiting for this person's step.
  const [status, setStatus] = useState(() => (canReview && canApprove ? '' : canApprove ? '6' : '1'));
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useLoans({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: status ? (Number(status) as LoanStatusCode) : undefined, searchTerm: searchTerm || undefined,
  });
  const [open, setOpen] = useState<Loan | null>(null);

  const columns: Column<Loan>[] = [
    { key: 'emp', header: 'Employee', cell: (l) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{l.employeeName}</span><span className="block text-xs text-slate-500">{l.employeeCode}</span></span>
    ) },
    { key: 'type', header: 'Type', cell: (l) => LoanType[l.loanType] },
    { key: 'amount', header: 'Amount', className: 'text-right', cell: (l) => <span className="tabular-nums">{formatMoney(l.principalAmount)}</span> },
    { key: 'emi', header: 'Monthly', className: 'text-right', cell: (l) => <span className="tabular-nums">{formatMoney(l.monthlyEmi)} × {l.tenureMonths}</span> },
    { key: 'left', header: 'Outstanding', className: 'text-right', cell: (l) => <span className="tabular-nums">{l.status === 2 ? formatMoney(l.remainingBalance) : '—'}</span> },
    { key: 'next', header: 'Next due', cell: (l) => formatDate(l.nextDueDate) },
    { key: 'status', header: 'Status', cell: (l) => <LoanStatusBadge status={l.status} /> },
  ];

  return (
    <>
      <PageHeader title="Loans" description="Loan and salary advance requests. Approved loans are recovered from payroll each month." />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="ln-status">
            <Select id="ln-status" className="w-48" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {LoanStatusOrder.map((v) => <option key={v} value={v}>{LoanStatus[v]}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="ln-search">
            <Input id="ln-search" className="w-56" placeholder="Name or code" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(l) => String(l.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={setOpen}
          empty={<EmptyState title="No loans" description={status === '1' ? 'No requests waiting for HR.' : status === '6' ? 'No requests waiting for finance.' : undefined} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <LoanReviewModal loan={open} canReview={canReview} canApprove={canApprove} onOpenChange={(v) => !v && setOpen(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.LoansView}><Loans /></RequirePermission>;
}
