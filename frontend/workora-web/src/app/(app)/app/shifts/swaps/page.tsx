'use client';

import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Select } from '@workora/shared/components/ui/input';
import { formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { ShiftTabs } from '@/features/shifts/components/shift-tabs';
import { SwapActionModal, SwapRequestModal } from '@/features/shifts/components/swap-dialogs';
import { useShiftSwaps } from '@/features/shifts/hooks/useShifts';
import { SwapMessages as Msg } from '@/features/shifts/messages';
import { addDaysIso, slotText, swapActions, swapTones } from '@/features/shifts/swaps';
import { ShiftSwapStatus, type ShiftSwap, type ShiftSwapStatusCode, type SwapAction } from '@/features/shifts/types';

/** Tomorrow in the viewer's calendar, the first day a swap can be asked for. */
function tomorrow(): string {
  const now = new Date();
  const today = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
  return addDaysIso(today, 1);
}

function Person({ name, code, slot }: { name: string; code: string; slot: ShiftSwap['requesterShift'] }) {
  return (
    <div className="min-w-0">
      <p className="truncate font-medium text-slate-900 dark:text-slate-100">{name} <span className="text-xs font-normal text-slate-500">{code}</span></p>
      <p className="truncate text-xs text-slate-500">{slotText(slot)}</p>
    </div>
  );
}

export default function ShiftSwapsPage() {
  const [status, setStatus] = useState<string>('');
  const { data, error, isLoading, mutate } = useShiftSwaps(status ? (Number(status) as ShiftSwapStatusCode) : undefined);
  const [asking, setAsking] = useState(false);
  const [target, setTarget] = useState<{ swap: ShiftSwap; action: SwapAction } | null>(null);

  const columns: Column<ShiftSwap>[] = [
    { key: 'day', header: Msg.Day, cell: (s) => formatDate(s.swapDate, 'EEE dd MMM yyyy') },
    { key: 'asked', header: 'Asked by', cell: (s) => <Person name={s.requesterName} code={s.requesterCode} slot={s.requesterShift} /> },
    { key: 'with', header: Msg.Colleague, cell: (s) => <Person name={s.colleagueName} code={s.colleagueCode} slot={s.colleagueShift} /> },
    { key: 'reason', header: Msg.Reason, cell: (s) => <span className="line-clamp-2 max-w-xs text-sm">{s.reason}</span> },
    {
      key: 'status',
      header: 'Status',
      cell: (s) => (
        <div>
          <Badge tone={swapTones[s.status] ?? 'neutral'}>{ShiftSwapStatus[s.status] ?? 'Unknown'}</Badge>
          {s.colleagueNote && <p className="mt-1 max-w-48 truncate text-xs text-slate-500" title={s.colleagueNote}>{Msg.ColleagueNote(s.colleagueNote)}</p>}
          {s.decisionNote && <p className="mt-1 max-w-48 truncate text-xs text-slate-500" title={s.decisionNote}>{Msg.HrNote(s.decisionNote)}</p>}
        </div>
      ),
    },
    {
      key: 'actions',
      header: '',
      className: 'w-56 text-right',
      cell: (s) => (
        <div className="flex justify-end gap-1">
          {swapActions(s).map((a) => (
            <Button key={a} size="sm" variant={a === 'accept' || a === 'approve' ? 'primary' : 'ghost'} onClick={() => setTarget({ swap: s, action: a })}>
              {Msg.Actions[a].label}
            </Button>
          ))}
        </div>
      ),
    },
  ];

  return (
    <>
      <PageHeader
        title={Msg.Title}
        description={Msg.Description}
        actions={data?.canAsk ? <Button onClick={() => setAsking(true)}>{Msg.Ask}</Button> : undefined}
      />
      <ShiftTabs />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap items-center gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <Select aria-label="Status" className="w-48" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">{Msg.AllSwaps}</option>
            {Object.entries(ShiftSwapStatus).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </Select>
          {!!data?.waitingForMe && <Badge tone="warning">{Msg.WaitingForYou(data.waitingForMe)}</Badge>}
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(s) => String(s.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          empty={<EmptyState title={status ? Msg.NothingInState : Msg.Nothing} />}
        />
      </Card>
      <SwapRequestModal open={asking} firstDay={tomorrow()} onOpenChange={setAsking} />
      <SwapActionModal target={target} onOpenChange={(v) => !v && setTarget(null)} />
    </>
  );
}
