'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { ComplianceTabs } from '@/features/compliance/components/compliance-tabs';
import { DeclarationStatusBadge } from '@/features/compliance/components/declaration-status';
import { ReviewDeclarationModal } from '@/features/compliance/components/review-declaration-modal';
import { financialYearLabel, financialYearOf, financialYearOptions } from '@/features/compliance/format';
import { useDeclarations } from '@/features/compliance/hooks/useCompliance';
import { DeclarationStatus, TaxRegime, type DeclarationStatusCode, type TaxDeclaration } from '@/features/compliance/types';
import { formatMoney } from '@/features/payroll/format';
import { localToday } from '@/lib/dates';

const PAGE_SIZE = 20;

function Declarations() {
  const current = financialYearOf(localToday());
  const [year, setYear] = useState(current);
  const [status, setStatus] = useState('1');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useDeclarations({
    pageNumber: page, pageSize: PAGE_SIZE, financialYear: year,
    status: status ? (Number(status) as DeclarationStatusCode) : undefined, searchTerm: searchTerm || undefined,
  });
  const canReview = useHasPermission(Permissions.ComplianceManage);
  const [open, setOpen] = useState<TaxDeclaration | null>(null);

  const columns: Column<TaxDeclaration>[] = [
    { key: 'emp', header: 'Employee', cell: (d) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{d.employeeName}</span><span className="block text-xs text-slate-500">{d.employeeCode}</span></span>
    ) },
    { key: 'regime', header: 'Regime', cell: (d) => TaxRegime[d.regime] },
    { key: 'total', header: 'Declared', className: 'text-right', cell: (d) => <span className="tabular-nums">{formatMoney(d.totalDeclared)}</span> },
    { key: 'submitted', header: 'Submitted', cell: (d) => formatDate(d.submittedAt) },
    { key: 'status', header: 'Status', cell: (d) => <DeclarationStatusBadge status={d.status} /> },
    { key: 'proofs', header: 'Proofs', cell: (d) => d.regime !== 1 ? <span className="text-slate-400">—</span>
      : d.proofsPending > 0 ? <Badge tone="warning">{d.proofsPending} to check</Badge>
      : d.proofsClosedAt ? <Badge tone="success">Closed</Badge>
      : <span className="text-sm text-slate-600 dark:text-slate-300">{d.proofs.length}</span> },
  ];

  return (
    <>
      <PageHeader title="Compliance" description="Employees' investment declarations. Verify them so payroll can deduct the right tax." />
      <ComplianceTabs />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Financial year" htmlFor="dl-year">
            <Select id="dl-year" className="w-36" value={year} onChange={(e) => { setYear(Number(e.target.value)); setPage(1); }}>
              {financialYearOptions(current).map((y) => <option key={y} value={y}>{financialYearLabel(y)}</option>)}
            </Select>
          </Field>
          <Field label="Status" htmlFor="dl-status">
            <Select id="dl-status" className="w-40" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(DeclarationStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="dl-search">
            <Input id="dl-search" className="w-56" placeholder="Name or code" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(d) => String(d.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={setOpen}
          empty={<EmptyState title="No declarations" description={status === '1' ? 'Nothing waiting for review.' : undefined} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <ReviewDeclarationModal declaration={open} canReview={canReview} onOpenChange={(v) => !v && setOpen(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.ComplianceView}><Declarations /></RequirePermission>;
}
