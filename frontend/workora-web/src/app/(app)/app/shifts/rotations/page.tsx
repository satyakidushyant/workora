'use client';

import { Pencil, Plus, Trash2, UserPlus, Users } from 'lucide-react';
import Link from 'next/link';
import { useMemo, useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { CycleStrip } from '@/features/shifts/components/rotation-chips';
import { AssignRotationModal, EndRotationModal, RotationModal } from '@/features/shifts/components/rotation-dialogs';
import { ShiftTabs } from '@/features/shifts/components/shift-tabs';
import { useRefreshRotations, useRotationMembers, useRotations } from '@/features/shifts/hooks/useRotations';
import { useShiftOptions } from '@/features/shifts/hooks/useShifts';
import { ShiftMessages } from '@/features/shifts/messages';
import { rotationSummary } from '@/features/shifts/rotation';
import { rotationsService } from '@/features/shifts/services/rotations.service';
import type { Rotation, RotationMember } from '@/features/shifts/types';
import { localToday } from '@/lib/dates';

function Members({ rotation, canManage, onEnd }: { rotation: Rotation; canManage: boolean; onEnd: (m: RotationMember) => void }) {
  const { data, error, isLoading, mutate } = useRotationMembers(rotation.uuid);
  const today = localToday();
  const columns: Column<RotationMember>[] = [
    {
      key: 'employee', header: 'Employee',
      cell: (m) => (
        <div className="min-w-0">
          <Link href={`/app/employees/${m.employeeId}`} className="text-slate-900 hover:underline dark:text-slate-100">{m.employeeName}</Link>
          <p className="truncate text-xs text-slate-500">{m.employeeCode}{m.departmentName ? ` · ${m.departmentName}` : ''}</p>
        </div>
      ),
    },
    { key: 'start', header: 'From', cell: (m) => <span>{formatDate(m.startDate)} <span className="text-xs text-slate-500">· day {m.startDay}</span></span> },
    { key: 'end', header: 'Until', cell: (m) => (m.endDate ? formatDate(m.endDate) : <Badge tone="success">Ongoing</Badge>) },
    { key: 'filled', header: 'Shifts filled to', cell: (m) => <span className="text-slate-500">{formatDate(m.filledUntil)}</span> },
    {
      key: 'actions', header: '', className: 'w-28 text-right',
      cell: (m) => canManage && (!m.endDate || m.endDate >= today) ? <div className="text-right"><Button size="sm" variant="ghost" onClick={() => onEnd(m)}>End</Button></div> : null,
    },
  ];
  return (
    <DataTable columns={columns} rows={data} rowKey={(m) => String(m.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
      empty={<EmptyState title="Nobody is on this rotation" description={canManage ? 'Use "Assign" to put people on it.' : undefined} />} />
  );
}

export default function RotationsPage() {
  const { data, error, isLoading, mutate } = useRotations();
  const { data: shiftData } = useShiftOptions();
  const shifts = shiftData?.items;
  const canManage = useHasPermission(Permissions.ShiftsManage);
  const refresh = useRefreshRotations();
  const [editing, setEditing] = useState<Rotation | null>(null);
  const [creating, setCreating] = useState(false);
  const [assigning, setAssigning] = useState<Rotation | null>(null);
  const [deleting, setDeleting] = useState<Rotation | null>(null);
  const [ending, setEnding] = useState<RotationMember | null>(null);
  const [openUuid, setOpenUuid] = useState<string | null>(null);
  const codeOf = useMemo(() => {
    const byId = new Map((shifts ?? []).map((s) => [s.id, s.code]));
    return (id: string) => byId.get(id) ?? '?';
  }, [shifts]);
  const open = data?.find((r) => r.uuid === openUuid) ?? null;

  const remove = async () => {
    if (!deleting) return;
    try {
      await rotationsService.remove(deleting.uuid);
      toast.success(ShiftMessages.RotationDeleted);
      if (openUuid === deleting.uuid) setOpenUuid(null);
      await refresh();
      setDeleting(null);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    }
  };

  return (
    <>
      <PageHeader title="Shifts" description="Rotations repeat a cycle of shifts and days off. People on one get their shifts and days off from it."
        actions={canManage && <Button onClick={() => setCreating(true)}><Plus className="h-4 w-4" /> New rotation</Button>} />
      <ShiftTabs />
      <CompanyNote />
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} />
        : isLoading || !data ? <div className="grid gap-5 md:grid-cols-2">{[0, 1].map((i) => <Skeleton key={i} className="h-52 rounded-3xl" />)}</div>
          : data.length === 0 ? (
            <Card><EmptyState title="No rotations yet" description="Create one for teams that change shifts, like a week of mornings, then a week of evenings." action={canManage ? <Button onClick={() => setCreating(true)}><Plus className="h-4 w-4" /> New rotation</Button> : undefined} /></Card>
          ) : (
            <div className="grid gap-5 md:grid-cols-2">
              {data.map((r) => {
                const days = r.days.map((d) => d.shiftId);
                const off = days.filter((d) => d === null).length;
                return (
                  <Card key={r.uuid} className={cn('flex flex-col p-6', openUuid === r.uuid && 'ring-2 ring-brand-400')}>
                    <div className="flex items-start justify-between gap-3">
                      <div className="min-w-0">
                        <h2 className="truncate text-xl font-normal tracking-tight text-slate-900 dark:text-slate-100">{r.name}</h2>
                        <p className="mt-0.5 text-sm text-slate-500">{r.cycleDays}-day cycle · {off} day{off === 1 ? '' : 's'} off</p>
                      </div>
                      <div className="text-right">
                        <p className="text-4xl font-extralight leading-none tabular-nums text-slate-900 dark:text-slate-50">{r.employees}</p>
                        <p className="text-xs text-slate-500">{r.employees === 1 ? 'person' : 'people'}</p>
                      </div>
                    </div>
                    {r.description && <p className="mt-2 text-sm text-slate-600 dark:text-slate-400">{r.description}</p>}
                    <div className="mt-4"><CycleStrip days={days} shifts={shifts} codeOf={codeOf} size={r.cycleDays > 21 ? 'sm' : 'md'} /></div>
                    <p className="mt-2 text-xs text-slate-500">{rotationSummary(days, codeOf)}</p>
                    <div className="mt-auto flex flex-wrap gap-2 pt-5">
                      <Button size="sm" variant="secondary" onClick={() => setOpenUuid(openUuid === r.uuid ? null : r.uuid)} aria-expanded={openUuid === r.uuid}><Users className="h-4 w-4" /> People</Button>
                      {canManage && <Button size="sm" onClick={() => setAssigning(r)}><UserPlus className="h-4 w-4" /> Assign</Button>}
                      {canManage && <Button size="sm" variant="ghost" onClick={() => setEditing(r)}><Pencil className="h-4 w-4" /> Edit</Button>}
                      {canManage && <Button size="sm" variant="ghost" onClick={() => setDeleting(r)} disabled={r.employees > 0} title={r.employees > 0 ? 'End everyone\'s rotation first' : undefined}><Trash2 className="h-4 w-4" /> Delete</Button>}
                    </div>
                  </Card>
                );
              })}
            </div>
          )}
      {open && (
        <Card className="mt-5">
          <CardHeader title={`People on ${open.name}`} description="Current and future. Shifts are filled 90 days ahead and extend every day." />
          <Members rotation={open} canManage={canManage} onEnd={setEnding} />
        </Card>
      )}
      <RotationModal open={creating || !!editing} rotation={editing} onOpenChange={(v) => { if (!v) { setCreating(false); setEditing(null); } }} />
      <AssignRotationModal rotation={assigning} onOpenChange={(v) => !v && setAssigning(null)} />
      <EndRotationModal member={ending} onOpenChange={(v) => !v && setEnding(null)} />
      <ConfirmModal open={!!deleting} onOpenChange={(v) => !v && setDeleting(null)} title={deleting ? `Delete ${deleting.name}?` : 'Delete rotation'}
        description="Only a rotation nobody has ever worked can be deleted." confirmLabel="Delete" danger onConfirm={remove} />
    </>
  );
}
