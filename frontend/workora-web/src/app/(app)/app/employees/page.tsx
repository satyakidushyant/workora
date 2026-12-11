'use client';

import { Plus, Search, Upload } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Can } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { EmployeeStatusBadge } from '@/features/employees/components/employee-status';
import { useEmployees, useLookup } from '@/features/employees/hooks/useEmployees';
import { EmploymentStatus, type Employee } from '@/features/employees/types';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { formatDate, initials } from '@workora/shared/lib/utils';

const PAGE_SIZE = 20;

const columns: Column<Employee>[] = [
  {
    key: 'name',
    header: 'Employee',
    cell: (e) => (
      <div className="flex items-center gap-3">
        <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-slate-100 text-xs font-semibold text-slate-600 dark:bg-slate-800 dark:text-slate-300">{initials(e.firstName, e.lastName)}</span>
        <div className="min-w-0">
          <p className="truncate font-medium text-slate-900 dark:text-slate-100">{e.fullName}</p>
          <p className="truncate text-xs text-slate-500">{e.employeeCode} · {e.email}</p>
        </div>
      </div>
    ),
  },
  { key: 'department', header: 'Department', cell: (e) => e.departmentName ?? '—' },
  { key: 'designation', header: 'Designation', cell: (e) => e.designationTitle ?? '—' },
  { key: 'branch', header: 'Branch', cell: (e) => e.branchName ?? '—' },
  { key: 'hired', header: 'Joined', cell: (e) => formatDate(e.hireDate) },
  { key: 'status', header: 'Status', cell: (e) => <EmployeeStatusBadge status={e.employmentStatus} /> },
];

export default function EmployeesPage() {
  const router = useRouter();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [departmentId, setDepartmentId] = useState('');
  const [branchId, setBranchId] = useState('');
  const [status, setStatus] = useState('');
  const searchTerm = useDebounce(search.trim());
  const { data: departments } = useLookup('departments');
  const { data: branches } = useLookup('branches');
  const filtered = !!(searchTerm || departmentId || branchId || status);
  const { data, error, isLoading, mutate } = useEmployees({
    pageNumber: page,
    pageSize: PAGE_SIZE,
    searchTerm: searchTerm || undefined,
    departmentId: departmentId ? Number(departmentId) : undefined,
    branchId: branchId ? Number(branchId) : undefined,
    status: status ? Number(status) : undefined,
  });

  return (
    <>
      <PageHeader
        title="Employees"
        description="People in the active company."
        actions={(
          <Can permission={Permissions.EmployeesCreate}>
            <div className="flex gap-2">
              <Button variant="secondary" asChild><Link href="/app/employees/import"><Upload className="h-4 w-4" /> Import</Link></Button>
              <Button asChild><Link href="/app/employees/new"><Plus className="h-4 w-4" /> Add employee</Link></Button>
            </div>
          </Can>
        )}
      />
      <Card>
        <div className="flex flex-wrap gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <div className="relative min-w-60 flex-1">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Search employees" placeholder="Search by name, code or email" className="pl-9" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </div>
          <Select aria-label="Filter by department" className="w-52" value={departmentId} onChange={(e) => { setDepartmentId(e.target.value); setPage(1); }}>
            <option value="">All departments</option>
            {departments?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
          <Select aria-label="Filter by branch" className="w-44" value={branchId} onChange={(e) => { setBranchId(e.target.value); setPage(1); }}>
            <option value="">All branches</option>
            {branches?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </Select>
          <Select aria-label="Filter by status" className="w-40" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
            <option value="">Any status</option>
            {Object.entries(EmploymentStatus).map(([v, label]) => <option key={v} value={v}>{label}</option>)}
          </Select>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(e) => e.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(e) => router.push(`/app/employees/${e.id}`)}
          empty={<EmptyState title={filtered ? 'No employees match' : 'No employees yet'} description={filtered ? 'Try a different search or filter.' : 'Add your first employee to get started.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
    </>
  );
}
