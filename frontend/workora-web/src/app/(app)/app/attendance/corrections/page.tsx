'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { AttendanceTabs } from '@/features/attendance/components/attendance-tabs';
import { CorrectionBadge } from '@/features/attendance/components/attendance-status';
import { approveEffect, formatCheckOut, formatTime } from '@/features/attendance/format';
import { useCorrections, useRefreshAttendance } from '@/features/attendance/hooks/useAttendance';
import { decisionSchema, type DecisionForm } from '@/features/attendance/schemas/attendance.schema';
import { attendanceService as svc } from '@/features/attendance/services/attendance.service';
import { CorrectionStatus, type Correction, type CorrectionStatusCode } from '@/features/attendance/types';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { AttendanceMessages } from '@/features/attendance/messages';

const PAGE_SIZE = 20;

function Times({ inTime, outTime, date }: { inTime: string | null; outTime: string | null; date: string }) {
  return <span className="tabular-nums">{formatTime(inTime)} – {formatCheckOut(outTime, date)}</span>;
}

function DecisionModal({ decision, isHr, onOpenChange }: { decision: { correction: Correction; approve: boolean } | null; isHr: boolean; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshAttendance();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<DecisionForm>({ resolver: zodResolver(decisionSchema) });
  useEffect(() => { if (decision) { setFormError(null); reset({ remarks: '' }); } }, [decision, reset]);
  if (!decision) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const { correction: c, approve } = decision;

  const onSubmit = async (v: DecisionForm) => {
    setFormError(null);
    // FR-APPR.2: a rejection always says why.
    if (!approve && !v.remarks) { setError('remarks', { message: AttendanceMessages.GiveRejectionReason }); return; }
    try {
      if (approve) toast.success((await svc.approve(c.id, v.remarks || null)) || AttendanceMessages.CorrectionApproved);
      else {
        await svc.reject(c.id, v.remarks || null);
        toast.success(AttendanceMessages.CorrectionRejected);
      }
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(ApiError.from(e).message);
    }
  };

  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={`${approve ? 'Approve' : 'Reject'} correction for ${c.employeeName ?? 'employee'}`}
      description={approve ? approveEffect(c, isHr) : AttendanceMessages.RejectKeeps}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="decision-form" loading={isSubmitting} variant={approve ? 'primary' : 'danger'}>{approve ? 'Approve' : 'Reject'}</Button></>}
    >
      <form id="decision-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <dl className="grid grid-cols-2 gap-3 rounded-lg bg-slate-50 p-3 text-sm dark:bg-slate-800/50">
          <div><dt className="text-xs text-slate-500">Day</dt><dd>{formatDate(c.attendanceDate, 'EEE dd MMM yyyy')}</dd></div>
          <div><dt className="text-xs text-slate-500">Reason</dt><dd>{c.reason}</dd></div>
          <div><dt className="text-xs text-slate-500">Recorded</dt><dd><Times inTime={c.originalCheckInTime} outTime={c.originalCheckOutTime} date={c.attendanceDate} /></dd></div>
          <div>
            <dt className="text-xs text-slate-500">Requested</dt>
            <dd><Times inTime={c.requestedCheckInTime ?? c.originalCheckInTime} outTime={c.requestedCheckOutTime ?? c.originalCheckOutTime} date={c.attendanceDate} /></dd>
          </div>
          {c.status === 4 && (
            <div className="col-span-2">
              <dt className="text-xs text-slate-500">Approved by the manager</dt>
              <dd>{c.managerApprovedAt ? formatDate(c.managerApprovedAt, 'dd MMM yyyy') : '—'}{c.managerRemarks ? ` · ${c.managerRemarks}` : ''}</dd>
            </div>
          )}
        </dl>
        <Field label={approve ? 'Note (optional)' : 'Reason for rejecting'} htmlFor="d-remarks" error={errors.remarks?.message}>
          <Textarea id="d-remarks" rows={2} {...register('remarks')} />
        </Field>
      </form>
    </Modal>
  );
}

export default function CorrectionsPage() {
  const [page, setPage] = useState(1);
  // "mine" lists what the viewer can decide now: their direct reports' pending requests, and for HR every open one.
  const [status, setStatus] = useState<string>('mine');
  const awaitingMe = status === 'mine';
  const { data, error, isLoading, mutate } = useCorrections({
    pageNumber: page,
    pageSize: PAGE_SIZE,
    status: status && !awaitingMe ? (Number(status) as CorrectionStatusCode) : undefined,
    awaitingMe: awaitingMe || undefined,
  });
  const isHr = useHasPermission(Permissions.AttendanceManage);
  const [decision, setDecision] = useState<{ correction: Correction; approve: boolean } | null>(null);

  const columns: Column<Correction>[] = [
    {
      key: 'employee',
      header: 'Employee',
      cell: (c) => (
        <div className="min-w-0">
          <p className="truncate font-medium text-slate-900 dark:text-slate-100">{c.employeeName ?? '—'}</p>
          <p className="truncate text-xs text-slate-500">{c.employeeCode}</p>
        </div>
      ),
    },
    { key: 'date', header: 'Day', cell: (c) => formatDate(c.attendanceDate, 'EEE dd MMM') },
    { key: 'recorded', header: 'Recorded', cell: (c) => <Times inTime={c.originalCheckInTime} outTime={c.originalCheckOutTime} date={c.attendanceDate} /> },
    {
      key: 'requested',
      header: 'Requested',
      cell: (c) => <span className="font-medium"><Times inTime={c.requestedCheckInTime ?? c.originalCheckInTime} outTime={c.requestedCheckOutTime ?? c.originalCheckOutTime} date={c.attendanceDate} /></span>,
    },
    { key: 'reason', header: 'Reason', cell: (c) => <span className="line-clamp-2 max-w-xs text-sm">{c.reason}</span> },
    { key: 'status', header: 'Status', cell: (c) => <div><CorrectionBadge status={c.status} />{c.managerRemarks && c.status === 4 && <p className="mt-1 max-w-48 truncate text-xs text-slate-500" title={c.managerRemarks}>{AttendanceMessages.ManagerNote(c.managerRemarks)}</p>}{c.approverRemarks && <p className="mt-1 max-w-48 truncate text-xs text-slate-500" title={c.approverRemarks}>{c.approverRemarks}</p>}</div> },
    {
      key: 'actions',
      header: '',
      className: 'w-44 text-right',
      cell: (c) =>
        c.canDecide ? (
          <div className="flex justify-end gap-1">
            <Button size="sm" variant="ghost" onClick={() => setDecision({ correction: c, approve: false })}>Reject</Button>
            <Button size="sm" onClick={() => setDecision({ correction: c, approve: true })}>Approve</Button>
          </div>
        ) : null,
    },
  ];

  return (
    <>
      <PageHeader title="Attendance" description="Employees ask for a correction when a check-in or check-out is wrong or missing." />
      <AttendanceTabs />
      <CompanyNote />
      <Card>
        <div className="border-b border-slate-200 p-4 dark:border-slate-800">
          <Select aria-label="Status" className="w-48" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
            <option value="mine">{AttendanceMessages.WaitingForMe}</option>
            <option value="">{AttendanceMessages.AllRequests}</option>
            {Object.entries(CorrectionStatus).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </Select>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(c) => c.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          empty={<EmptyState title={awaitingMe ? AttendanceMessages.NothingForYou : status === '1' || status === '4' ? AttendanceMessages.NothingWaiting : AttendanceMessages.NoRequests} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <DecisionModal decision={decision} isHr={isHr} onOpenChange={(v) => !v && setDecision(null)} />
    </>
  );
}
