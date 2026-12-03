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
import { ExpenseReviewModal } from '@/features/expenses/components/expense-review-modal';
import { ExpenseStatusBadge } from '@/features/expenses/components/expense-status';
import { useExpenses } from '@/features/expenses/hooks/useExpenses';
import { ExpenseCategory, ExpenseStatus, type ExpenseCategoryCode, type ExpenseClaim, type ExpenseStatusCode } from '@/features/expenses/types';
import { formatMoney } from '@/features/payroll/format';

const PAGE_SIZE = 20;

function Expenses() {
  const isFinance = useHasPermission(Permissions.ExpensesFinance);
  const [status, setStatus] = useState(isFinance ? '' : '1');
  const [category, setCategory] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useExpenses({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: status ? (Number(status) as ExpenseStatusCode) : undefined,
    category: category ? (Number(category) as ExpenseCategoryCode) : undefined,
    searchTerm: searchTerm || undefined,
  });
  const [open, setOpen] = useState<ExpenseClaim | null>(null);

  const columns: Column<ExpenseClaim>[] = [
    { key: 'emp', header: 'Employee', cell: (c) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{c.employeeName}</span><span className="block text-xs text-slate-500">{c.employeeCode}</span></span>
    ) },
    { key: 'date', header: 'Date', cell: (c) => formatDate(c.expenseDate) },
    { key: 'cat', header: 'Category', cell: (c) => ExpenseCategory[c.category] },
    { key: 'desc', header: 'For', cell: (c) => <span className="line-clamp-1 max-w-xs">{c.description}</span> },
    { key: 'amount', header: 'Amount', className: 'text-right', cell: (c) => <span className="tabular-nums">{formatMoney(c.amount)}</span> },
    { key: 'status', header: 'Status', cell: (c) => <ExpenseStatusBadge status={c.status} /> },
  ];

  return (
    <>
      <PageHeader title="Expenses"
        description={isFinance ? 'Expense claims across the company. Claims approved for payment are paid with the next payroll.'
          : 'Expense claims from the people who report to you.'} />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Status" htmlFor="ex-status">
            <Select id="ex-status" className="w-48" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(ExpenseStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Category" htmlFor="ex-cat">
            <Select id="ex-cat" className="w-40" value={category} onChange={(e) => { setCategory(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(ExpenseCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="ex-search">
            <Input id="ex-search" className="w-56" placeholder="Name or code" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(c) => String(c.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={setOpen}
          empty={<EmptyState title="No claims" description={status === '1' ? 'Nothing waiting for review.' : undefined} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <ExpenseReviewModal claim={open} onOpenChange={(v) => !v && setOpen(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.ExpensesView}><Expenses /></RequirePermission>;
}
