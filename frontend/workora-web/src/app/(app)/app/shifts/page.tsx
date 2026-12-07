'use client';

import { Plus, Search } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Input } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { RowActions } from '@/features/company-setup/components/row-actions';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { ShiftModal } from '@/features/shifts/components/shift-modal';
import { ShiftTabs } from '@/features/shifts/components/shift-tabs';
import { useRefreshShifts, useShifts } from '@/features/shifts/hooks/useShifts';
import { shiftsService as svc } from '@/features/shifts/services/shifts.service';
import { dayThresholdsLabel, formatMinutes, formatShiftTimes, workMinutes } from '@/features/shifts/time';
import type { Shift } from '@/features/shifts/types';
import { ShiftMessages } from '@/features/shifts/messages';

const PAGE_SIZE = 20;

export default function ShiftsPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useShifts({ pageNumber: page, pageSize: PAGE_SIZE, searchTerm: searchTerm || undefined });
  const { data: branches } = useLookup('branches');
  const refresh = useRefreshShifts();
  const canManage = useHasPermission(Permissions.ShiftsManage);
  const [modal, setModal] = useState<{ open: boolean; editing: Shift | null }>({ open: false, editing: null });
  const [deleting, setDeleting] = useState<Shift | null>(null);
  const branchName = (id: number | null) => (id == null ? 'All branches' : branches?.find((b) => b.id === id)?.name ?? '—');

  const columns: Column<Shift>[] = [
    { key: 'code', header: 'Code', cell: (s) => <code className="text-xs">{s.code}</code> },
    {
      key: 'name',
      header: 'Shift',
      cell: (s) => (
        <div className="min-w-0">
          <p className="flex items-center gap-2 font-medium text-slate-900 dark:text-slate-100">{s.name}{s.spansMidnight && <Badge tone="info">Night</Badge>}</p>
          {s.description && <p className="truncate text-xs text-slate-500">{s.description}</p>}
        </div>
      ),
    },
    { key: 'time', header: 'Timing', cell: (s) => <span className="tabular-nums">{formatShiftTimes(s)}</span> },
    { key: 'work', header: 'Working time', cell: (s) => `${formatMinutes(workMinutes(s))} (break ${formatMinutes(s.breakMinutes)})` },
    { key: 'grace', header: 'Grace', cell: (s) => (s.gracePeriodMinutes ? `${s.gracePeriodMinutes} min` : 'None') },
    { key: 'short', header: 'Short days', cell: (s) => <span className="text-sm">{dayThresholdsLabel(s) ?? 'Not applied'}</span> },
    { key: 'branch', header: 'Branch', cell: (s) => branchName(s.branchId) },
    {
      key: 'actions',
      header: '',
      className: 'w-24',
      cell: (s) => (canManage ? <RowActions label={s.name} onEdit={() => setModal({ open: true, editing: s })} onDelete={() => setDeleting(s)} /> : null),
    },
  ];

  return (
    <>
      <PageHeader
        title="Shifts"
        description="Working hours of the active company. Late marks and overtime are worked out from these."
        actions={canManage && <Button onClick={() => setModal({ open: true, editing: null })}><Plus className="h-4 w-4" /> Add shift</Button>}
      />
      <ShiftTabs />
      <CompanyNote />
      <Card>
        <div className="border-b border-slate-200 p-4 dark:border-slate-800">
          <div className="relative max-w-md">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Search shifts" placeholder="Search by name or code" className="pl-9" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </div>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(s) => s.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={canManage ? (s) => setModal({ open: true, editing: s }) : undefined}
          empty={<EmptyState title={searchTerm ? 'No shifts match' : 'No shifts yet'} description={searchTerm ? undefined : 'Add a shift, then assign it to employees on the Roster tab.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <ShiftModal open={modal.open} onOpenChange={(open) => setModal((m) => ({ ...m, open }))} editing={modal.editing} />
      <ConfirmModal
        open={!!deleting}
        onOpenChange={(v) => !v && setDeleting(null)}
        title={`Delete ${deleting?.name}?`}
        description="A shift that has ever been assigned or used in attendance cannot be deleted."
        confirmLabel="Delete"
        danger
        onConfirm={async () => {
          try {
            await svc.remove(deleting!.id);
          } catch (e) {
            const err = ApiError.from(e);
            toast.error(ShiftMessages.CouldNotDeleteShift, err.status === 409 ? ShiftMessages.ItHasBeenAssignedTo : err.message);
            throw e;
          }
          toast.success(ShiftMessages.ShiftDeleted);
          await refresh();
        }}
      />
    </>
  );
}
