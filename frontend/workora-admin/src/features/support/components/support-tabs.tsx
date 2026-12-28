'use client';

import { useState, type ReactNode } from 'react';
import useSWR from 'swr';
import { Badge, statusTone } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { Input } from '@workora/shared/components/ui/input';
import { supportLogColumns } from '@workora/shared/components/support/support-log-columns';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { ApiError } from '@workora/shared/lib/api-error';
import type { SupportTarget } from '@workora/shared/lib/axios';
import { formatDate, formatNumber } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { keys } from '@/lib/swr-keys';
import { SupportViewMessages as M } from '../messages';
import { supportService } from '../services/support.service';
import type {
  SupportBranch, SupportDepartment, SupportDesignation, SupportEmployee, SupportLeaveRequest, SupportPayrollRun, SupportUser,
} from '../types';

const PAGE_SIZE = 20;
const EMPLOYMENT_STATUS: Record<number, string> = { 1: 'Active', 2: 'Probation', 3: 'On leave', 4: 'Resigned', 5: 'Terminated' };
const activeBadge = (active: boolean) => <Badge tone={active ? 'success' : 'neutral'}>{active ? M.Active : M.Inactive}</Badge>;
const money = (n: number) => n.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

const employeeColumns: Column<SupportEmployee>[] = [
  { key: 'code', header: 'Code', cell: (e) => e.employeeCode },
  { key: 'name', header: 'Name', cell: (e) => <span className="font-medium">{e.fullName}</span> },
  { key: 'dept', header: 'Department', cell: (e) => e.departmentName ?? '—' },
  { key: 'title', header: 'Designation', cell: (e) => e.designationTitle ?? '—' },
  { key: 'branch', header: 'Branch', cell: (e) => e.branchName ?? '—' },
  { key: 'hired', header: 'Hired', cell: (e) => formatDate(e.hireDate) },
  { key: 'status', header: 'Status', cell: (e) => { const s = EMPLOYMENT_STATUS[e.employmentStatus] ?? '—'; return <Badge tone={statusTone(s)}>{s}</Badge>; } },
];

const departmentColumns: Column<SupportDepartment>[] = [
  { key: 'code', header: 'Code', cell: (d) => d.code },
  { key: 'name', header: 'Name', cell: (d) => <span className="font-medium">{d.name}</span> },
  { key: 'parent', header: 'Part of', cell: (d) => d.parentDepartmentName ?? '—' },
  { key: 'designations', header: 'Designations', className: 'text-right tabular-nums', cell: (d) => formatNumber(d.designationsCount) },
  { key: 'status', header: 'Status', cell: (d) => activeBadge(d.isActive) },
];

const designationColumns: Column<SupportDesignation>[] = [
  { key: 'title', header: 'Title', cell: (d) => <span className="font-medium">{d.title}</span> },
  { key: 'dept', header: 'Department', cell: (d) => d.departmentName ?? '—' },
  { key: 'level', header: 'Level', className: 'text-right tabular-nums', cell: (d) => d.level },
  { key: 'grade', header: 'Grade', cell: (d) => d.grade ?? '—' },
  { key: 'status', header: 'Status', cell: (d) => activeBadge(d.isActive) },
];

const branchColumns: Column<SupportBranch>[] = [
  { key: 'code', header: 'Code', cell: (b) => b.code },
  { key: 'name', header: 'Name', cell: (b) => <span className="font-medium">{b.name}{b.isHeadOffice && <Badge tone="info" className="ml-2">{M.HeadOffice}</Badge>}</span> },
  { key: 'location', header: 'Location', cell: (b) => b.location || '—' },
  { key: 'tz', header: 'Time zone', cell: (b) => b.timezone },
  { key: 'status', header: 'Status', cell: (b) => activeBadge(b.isActive) },
];

const leaveColumns: Column<SupportLeaveRequest>[] = [
  { key: 'who', header: 'Employee', cell: (l) => <span className="font-medium">{l.employeeName ?? '—'}{l.employeeCode && <span className="ml-1 text-slate-500">({l.employeeCode})</span>}</span> },
  { key: 'type', header: 'Leave type', cell: (l) => l.leaveTypeName ?? '—' },
  { key: 'dates', header: 'Dates', cell: (l) => `${formatDate(l.startDate)} – ${formatDate(l.endDate)}` },
  { key: 'days', header: 'Days', className: 'text-right tabular-nums', cell: (l) => l.daysCount },
  { key: 'status', header: 'Status', cell: (l) => { const s = M.LeaveStatus[l.status] ?? '—'; return <Badge tone={l.status === 3 ? 'success' : l.status === 4 || l.status === 5 ? 'neutral' : 'warning'}>{s}</Badge>; } },
];

const payrollColumns: Column<SupportPayrollRun>[] = [
  { key: 'period', header: 'Period', cell: (p) => <span className="font-medium">{formatDate(`${p.periodYear}-${String(p.periodMonth).padStart(2, '0')}-01`, 'MMM yyyy')}{p.runType !== 1 && <span className="ml-1 text-slate-500">({M.OffCycle})</span>}</span> },
  { key: 'people', header: 'Employees', className: 'text-right tabular-nums', cell: (p) => formatNumber(p.totalEmployees) },
  { key: 'net', header: 'Net pay', className: 'text-right tabular-nums', cell: (p) => money(p.totalNetPay) },
  { key: 'status', header: 'Status', cell: (p) => { const s = M.PayrollStatus[p.status] ?? '—'; return <Badge tone={p.status === 4 ? 'success' : p.status === 5 ? 'neutral' : 'info'}>{s}</Badge>; } },
];

/** The row key: the uuid, which company-structure, employee and user rows carry as their id (FR-AC.17). */
const rowKeyOf = (r: { uuid: string } | { id: string }) => ('uuid' in r ? r.uuid : r.id);

/** One read-only paged list of the organization, in the selected company. */
function PagedList<T extends { uuid: string } | { id: string }>({ target, path, columns, searchable, before }: {
  target: SupportTarget; path: string; columns: Column<T>[]; searchable?: string; before?: ReactNode;
}) {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const searchTerm = useDebounce(search.trim(), 300) || undefined;
  const q = { pageNumber: page, pageSize: PAGE_SIZE, searchTerm };
  const { data, error, isLoading, mutate } = useSWR(
    keys.support.list(target.tenantUuid, target.companyUuid ?? 'default', path, q),
    () => supportService.list<T>(target, path, q),
    { keepPreviousData: true },
  );
  return (
    <>
      {before}
      {searchable && (
        <div className="border-b border-slate-200 p-4 dark:border-slate-800">
          <Input placeholder={searchable} value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} className="max-w-sm" aria-label={searchable} />
        </div>
      )}
      <DataTable columns={columns} rows={data?.items} rowKey={rowKeyOf} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </>
  );
}

type UserAction = 'unlock' | 'activate' | 'deactivate' | 'link';

/** Users, with fix-it actions when the view was opened with Allow changes. */
function UsersTab({ target, canWrite }: { target: SupportTarget; canWrite: boolean }) {
  const [page, setPage] = useState(1);
  const [pending, setPending] = useState<{ user: SupportUser; action: UserAction } | null>(null);
  const q = { pageNumber: page, pageSize: PAGE_SIZE };
  const { data, error, isLoading, mutate } = useSWR(keys.support.users(target.tenantUuid, q), () => supportService.users(target, q), { keepPreviousData: true });

  const columns: Column<SupportUser>[] = [
    { key: 'name', header: 'Name', cell: (u) => <span className="font-medium">{u.fullName}</span> },
    { key: 'email', header: 'Email', cell: (u) => u.email },
    { key: 'company', header: 'Company', cell: (u) => u.companyName ?? '—' },
    { key: 'roles', header: 'Roles', cell: (u) => u.roles.join(', ') || '—' },
    { key: 'status', header: 'Status', cell: (u) => <span className="flex gap-1">{activeBadge(u.isActive)}{u.isLockedOut && <Badge tone="danger">{M.Locked}</Badge>}</span> },
  ];
  if (target.allowChanges) {
    columns.push({
      key: 'actions', header: M.Actions, cell: (u) => (
        <span className="flex flex-wrap gap-1">
          {u.isLockedOut && <Button size="sm" variant="secondary" onClick={() => setPending({ user: u, action: 'unlock' })}>{M.Unlock}</Button>}
          {u.isActive && <Button size="sm" variant="secondary" onClick={() => setPending({ user: u, action: 'link' })}>{M.SendLink}</Button>}
          {u.isActive
            ? <Button size="sm" variant="ghost" onClick={() => setPending({ user: u, action: 'deactivate' })}>{M.Deactivate}</Button>
            : <Button size="sm" variant="secondary" onClick={() => setPending({ user: u, action: 'activate' })}>{M.Activate}</Button>}
        </span>
      ),
    });
  }

  const copy = pending && {
    unlock: { title: M.UnlockTitle(pending.user.fullName), text: M.UnlockText, label: M.Unlock, danger: false, run: () => supportService.unlock(target, pending.user.id) },
    activate: { title: M.ActivateTitle(pending.user.fullName), text: M.ActivateText, label: M.Activate, danger: false, run: () => supportService.activate(target, pending.user.id) },
    deactivate: { title: M.DeactivateTitle(pending.user.fullName), text: M.DeactivateText, label: M.Deactivate, danger: true, run: () => supportService.deactivate(target, pending.user.id) },
    link: { title: M.SendLinkTitle(pending.user.email), text: M.SendLinkText, label: M.SendLink, danger: false, run: () => supportService.sendPasswordLink(target, pending.user.id) },
  }[pending.action];

  return (
    <>
      {!target.allowChanges && canWrite && <p className="border-b border-slate-200 px-4 py-3 text-sm text-slate-500 dark:border-slate-800">{M.ActionsHint}</p>}
      <DataTable columns={columns} rows={data?.items} rowKey={(u) => u.id} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      {copy && (
        <ConfirmModal
          open
          onOpenChange={(v) => { if (!v) setPending(null); }}
          title={copy.title}
          description={copy.text}
          confirmLabel={copy.label}
          danger={copy.danger}
          onConfirm={async () => {
            try {
              toast.success((await copy.run()) || M.Done);
              await mutate();
            } catch (e) {
              toast.error(ApiError.from(e).message);
              throw e;
            }
          }}
        />
      )}
    </>
  );
}

function LogTab({ target }: { target: SupportTarget }) {
  const [page, setPage] = useState(1);
  const { data, error, isLoading, mutate } = useSWR(keys.support.log(target.tenantUuid, page), () => supportService.log(target, page));
  return (
    <>
      <DataTable columns={supportLogColumns} rows={data?.items} rowKey={(l) => l.uuid} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      {data && <Pagination page={page} pageSize={10} total={data.totalCount} onPage={setPage} />}
    </>
  );
}

export type SupportTab = (typeof M.Tabs)[number];

/** The body of one Support view tab. Companies are passed in, as the page also uses them for the company picker. */
export function SupportTabBody({ tab, target, canWrite, companies }: { tab: SupportTab; target: SupportTarget; canWrite: boolean; companies: ReactNode }) {
  switch (tab) {
    case 'Employees': return <PagedList<SupportEmployee> target={target} path="/api/v1/employees" columns={employeeColumns} searchable="Search by name, code or email" />;
    case 'Users': return <UsersTab target={target} canWrite={canWrite} />;
    case 'Departments': return <PagedList<SupportDepartment> target={target} path="/api/v1/departments" columns={departmentColumns} />;
    case 'Designations': return <PagedList<SupportDesignation> target={target} path="/api/v1/designations" columns={designationColumns} />;
    case 'Branches': return <PagedList<SupportBranch> target={target} path="/api/v1/branches" columns={branchColumns} />;
    case 'Leave': return <PagedList<SupportLeaveRequest> target={target} path="/api/v1/leave/requests" columns={leaveColumns} />;
    case 'Payroll': return <PagedList<SupportPayrollRun> target={target} path="/api/v1/payroll/runs" columns={payrollColumns} />;
    case 'Companies': return <>{companies}</>;
    case 'Support log': return <LogTab target={target} />;
  }
}
