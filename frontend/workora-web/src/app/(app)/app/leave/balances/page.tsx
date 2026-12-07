'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { AllocationModal } from '@/features/leave/components/allocation-modal';
import { LeaveTabs } from '@/features/leave/components/leave-tabs';
import { formatDays, leaveYearChoices } from '@/features/leave/format';
import { useLeaveBalances } from '@/features/leave/hooks/useLeave';
import type { LeaveBalance } from '@/features/leave/types';
import { localToday } from '@/lib/dates';

function LeaveBalancesPage() {
  const [employeeId, setEmployeeId] = useState<number | null>(null);
  const [employeeName, setEmployeeName] = useState('the employee');
  // null: the current leave year, which the server works out from the company's settings.
  const [year, setYear] = useState<number | null>(null);
  const { data, error, isLoading, mutate } = useLeaveBalances(employeeId, year ?? 0);
  const choices = leaveYearChoices(localToday(), data?.[0]?.yearStartMonth ?? 1);
  const canManage = useHasPermission(Permissions.LeaveManage);
  const [editing, setEditing] = useState<LeaveBalance | null>(null);

  const columns: Column<LeaveBalance>[] = [
    { key: 'type', header: 'Leave type', cell: (b) => <div><p className="font-medium text-slate-900 dark:text-slate-100">{b.leaveTypeName}</p><code className="text-xs text-slate-500">{b.leaveTypeCode}</code></div> },
    { key: 'given', header: 'Given', cell: (b) => <span className="tabular-nums">{formatDays(b.allocatedDays)}{b.id === 0 && <span className="ml-1 text-xs text-slate-500">(by policy)</span>}{b.carriedForwardDays > 0 && <span className="ml-1 text-xs text-slate-500">incl. {formatDays(b.carriedForwardDays)} carried</span>}</span> },
    { key: 'taken', header: 'Taken', cell: (b) => <span className="tabular-nums">{formatDays(b.usedDays)}</span> },
    { key: 'waiting', header: 'Waiting', cell: (b) => <span className="tabular-nums">{formatDays(b.pendingDays)}</span> },
    { key: 'left', header: 'Left', cell: (b) => <span className={`font-medium tabular-nums ${b.availableDays < 0 ? 'text-red-600' : ''}`}>{formatDays(b.availableDays)}</span> },
    { key: 'actions', header: '', className: 'w-28 text-right', cell: (b) => (canManage ? <Button size="sm" variant="ghost" onClick={() => setEditing(b)}>Change</Button> : null) },
  ];

  return (
    <>
      <PageHeader title="Leave" description="Days given, taken and left for one employee." />
      <LeaveTabs />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-start gap-4 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label="Employee" htmlFor="bal-emp" className="w-full max-w-md">
            <EmployeePicker id="bal-emp" value={employeeId} onChange={setEmployeeId} onLabel={(l) => setEmployeeName(l ?? 'the employee')} />
          </Field>
          <Field label="Year" htmlFor="bal-year">
            <Select id="bal-year" className="w-28" value={year ?? data?.[0]?.year ?? choices[1]?.value} onChange={(e) => setYear(Number(e.target.value))}>
              {choices.map((y) => <option key={y.value} value={y.value}>{y.label}</option>)}
            </Select>
          </Field>
        </div>
        {employeeId ? (
          <DataTable
            columns={columns}
            rows={data}
            rowKey={(b) => String(b.leaveTypeId)}
            loading={isLoading}
            error={error?.message}
            onRetry={() => mutate()}
            empty={<EmptyState title="No leave types" description="Add leave types on the Leave types tab first." />}
          />
        ) : (
          <EmptyState title="Choose an employee" description="Their balance for each leave type appears here." />
        )}
      </Card>
      <AllocationModal target={editing ? { balance: editing, employeeName } : null} onOpenChange={(v) => !v && setEditing(null)} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.LeaveView}><LeaveBalancesPage /></RequirePermission>;
}
