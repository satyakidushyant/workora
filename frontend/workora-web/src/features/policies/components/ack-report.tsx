'use client';

import { useState } from 'react';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { formatDate } from '@workora/shared/lib/utils';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { usePolicyAcknowledgments } from '../hooks/usePolicies';
import type { PolicyAckFilterCode, PolicyAckRow, PolicyDetail } from '../types';
import { AckProgress } from './badges';

const PAGE_SIZE = 20;

/** Who acknowledged the version in force and who has not (FR-35.3). HR only. */
export function AckReport({ policy: p }: { policy: PolicyDetail }) {
  const [filter, setFilter] = useState<'' | `${PolicyAckFilterCode}`>('2');
  const [departmentId, setDepartmentId] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data: departments } = useLookup('departments');
  const { data, error, isLoading, mutate } = usePolicyAcknowledgments(p.id, {
    pageNumber: page, pageSize: PAGE_SIZE,
    filter: filter ? (Number(filter) as PolicyAckFilterCode) : undefined,
    departmentId: departmentId ? Number(departmentId) : undefined,
    searchTerm: searchTerm || undefined,
  }, true);

  const columns: Column<PolicyAckRow>[] = [
    { key: 'name', header: 'Employee', cell: (r) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{r.employeeName}</span>
        <span className="block text-xs text-slate-500">{r.employeeCode}{r.departmentName ? ` · ${r.departmentName}` : ''}</span></span>
    ) },
    { key: 'at', header: 'Acknowledged', cell: (r) => (r.acknowledgedAt
      ? <span className="text-sm">{formatDate(r.acknowledgedAt)}</span>
      : <span className="text-sm text-amber-700 dark:text-amber-400">Not yet</span>) },
  ];

  return (
    <Card>
      <CardHeader title={`Acknowledgments of version ${p.current?.number ?? ''}`}
        description="Current employees: people who joined later are asked too; people who left are not counted."
        actions={data && <AckProgress acknowledged={data.acknowledged} audience={data.audience} />} />
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label="Show" htmlFor="pa-filter">
          <Select id="pa-filter" className="w-44" value={filter} onChange={(e) => { setFilter(e.target.value as typeof filter); setPage(1); }}>
            <option value="2">Not yet acknowledged</option>
            <option value="1">Acknowledged</option>
            <option value="">Everyone</option>
          </Select>
        </Field>
        <Field label="Department" htmlFor="pa-dept">
          <Select id="pa-dept" className="w-44" value={departmentId} onChange={(e) => { setDepartmentId(e.target.value); setPage(1); }}>
            <option value="">All</option>
            {departments?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </Field>
        <Field label="Search" htmlFor="pa-search">
          <Input id="pa-search" className="w-56" placeholder="Name or code" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        </Field>
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(r) => String(r.employeeId)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        empty={<EmptyState title={filter === '2' ? 'Everyone has acknowledged it' : 'Nobody here'} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}
