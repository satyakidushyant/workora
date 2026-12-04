'use client';

import { Check, FileText, RotateCcw, Undo2, Upload, X } from 'lucide-react';
import { useRef, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { ApiError } from '@workora/shared/lib/api-error';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { OnboardingMessages } from '@/features/onboarding/messages';
import { documentHint, dueLabel, groupByOwner, todayIst } from '../format';
import { useRefreshOnboarding } from '../hooks/useOnboarding';
import { documentProblem } from '../schemas/onboarding.schema';
import { onboardingService as svc } from '../services/onboarding.service';
import { OnboardingDocument, OnboardingOwner, type ItemMove, type OnboardingDetail, type OnboardingItem } from '../types';
import { ItemStatusBadge } from './badges';
import { ReasonModal } from './reason-modal';

const DOCUMENT_ACCEPT = '.pdf,.jpg,.jpeg,.png,.webp,application/pdf,image/jpeg,image/png,image/webp';

type Asking = { item: OnboardingItem; move: 'send-back' | 'waive' } | null;

/** The items of one onboarding, grouped by who does them, with what the signed-in user may do on each. */
export function OnboardingItems({ detail }: { detail: OnboardingDetail }) {
  const refresh = useRefreshOnboarding();
  const [asking, setAsking] = useState<Asking>(null);
  const today = todayIst();
  const groups = groupByOwner(detail.items);
  const wasComplete = detail.onboarding.status === 2;

  const afterChange = async (result: OnboardingDetail, message: string) => {
    toast.success(!wasComplete && result.onboarding.status === 2 ? OnboardingMessages.AllDone : message);
    await refresh();
  };

  const move = async (item: OnboardingItem, m: ItemMove, note?: string) => {
    const result = await svc.move(item.id, m, note);
    const message = m === 'complete' ? (item.status === 2 ? OnboardingMessages.Accepted : OnboardingMessages.Done)
      : m === 'send-back' ? OnboardingMessages.SentBack : m === 'waive' ? OnboardingMessages.Waived : OnboardingMessages.Reopened;
    await afterChange(result, message);
  };

  return (
    <div className="space-y-6">
      {groups.map((g) => (
        <section key={g.owner} aria-labelledby={`onb-group-${g.owner}`}>
          <h3 id={`onb-group-${g.owner}`} className="mb-2 text-sm font-medium text-slate-700 dark:text-slate-300">
            {g.owner === 5 && detail.isSelf ? 'For you' : OnboardingOwner[g.owner]}
          </h3>
          <ul className="divide-y divide-slate-200 rounded-lg border border-slate-200 dark:divide-slate-800 dark:border-slate-800">
            {g.items.map((item) => (
              <ItemRow key={item.id} item={item} today={today} isSelf={detail.isSelf}
                onMove={(m) => (m === 'send-back' || m === 'waive' ? setAsking({ item, move: m }) : move(item, m))}
                onUploaded={(r) => afterChange(r, OnboardingMessages.Uploaded)} />
            ))}
          </ul>
        </section>
      ))}

      <ReasonModal open={asking?.move === 'send-back'} onOpenChange={(v) => !v && setAsking(null)}
        title="Send the document back" description="The employee sees your reason and hands in a new one." label="What is wrong with it"
        confirmLabel="Send back" onSubmit={(r) => move(asking!.item, 'send-back', r)} />
      <ReasonModal open={asking?.move === 'waive'} onOpenChange={(v) => !v && setAsking(null)}
        title="Mark as not needed" description="The item no longer counts towards onboarding. You can reopen it later." label="Why it is not needed"
        confirmLabel="Not needed" onSubmit={(r) => move(asking!.item, 'waive', r)} />
    </div>
  );
}

function ItemRow({ item, today, isSelf, onMove, onUploaded }: {
  item: OnboardingItem; today: string; isSelf: boolean;
  onMove: (m: ItemMove) => Promise<void> | void;
  onUploaded: (r: OnboardingDetail) => Promise<void>;
}) {
  const [busy, setBusy] = useState<ItemMove | 'upload' | 'open' | null>(null);
  const fileInput = useRef<HTMLInputElement>(null);
  const a = item.actions;
  const open = item.status === 1 || item.status === 2;
  const hint = isSelf ? documentHint(item) : null;

  const run = async (what: ItemMove | 'upload' | 'open', fn: () => Promise<void> | void) => {
    setBusy(what);
    try {
      await fn();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  const upload = (file: File | undefined) => {
    if (fileInput.current) fileInput.current.value = '';
    if (!file) return;
    const problem = documentProblem(file);
    if (problem) { toast.error(problem); return; }
    void run('upload', async () => onUploaded(await svc.upload(item.id, file)));
  };

  return (
    <li className="flex flex-col gap-3 p-3 sm:flex-row sm:items-start sm:justify-between">
      <div className="min-w-0">
        <p className={cn('text-sm font-medium', item.status === 4 ? 'text-slate-400 line-through' : 'text-slate-900 dark:text-slate-100')}>
          {item.title}{!item.isMandatory && <span className="ml-1.5 text-xs font-normal text-slate-400">(optional)</span>}
        </p>
        {item.description && <p className="mt-0.5 text-sm text-slate-500">{item.description}</p>}
        <p className="mt-1 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-slate-500">
          {open
            ? <span className={cn(item.isOverdue && 'font-medium text-red-600 dark:text-red-400')}>{dueLabel(item.dueDate, today)} · {formatDate(item.dueDate)}</span>
            : item.status === 3
              ? <span>Done{item.completedByName ? ` by ${item.completedByName}` : ''}{item.completedAt ? ` on ${formatDate(item.completedAt)}` : ''}</span>
              : <span>Not needed</span>}
          {item.documentType && <span className="inline-flex items-center gap-1"><FileText className="h-3.5 w-3.5" aria-hidden />{OnboardingDocument[item.documentType]}</span>}
          {item.hasFile && (a.download
            ? <button type="button" className="text-brand-600 hover:underline disabled:opacity-60" disabled={busy === 'open'}
                onClick={() => run('open', () => svc.openDocument(item.id))}>{item.fileName ?? 'View document'}</button>
            : <span>{item.fileName}</span>)}
        </p>
        {hint && <p className="mt-1 text-xs text-amber-700 dark:text-amber-400">{hint}</p>}
        {!hint && item.note && (item.status === 1 || item.status === 4) && (
          <p className="mt-1 text-xs text-slate-500">{item.status === 4 ? 'Reason' : 'Sent back'}: {item.note}</p>
        )}
      </div>
      <div className="flex shrink-0 flex-wrap items-center gap-2">
        <ItemStatusBadge item={item} />
        {a.upload && (
          <>
            <input ref={fileInput} type="file" accept={DOCUMENT_ACCEPT} className="sr-only" aria-label={`Upload ${item.title}`}
              onChange={(e) => upload(e.target.files?.[0])} />
            <Button size="sm" variant={item.status === 1 ? 'primary' : 'secondary'} loading={busy === 'upload'} onClick={() => fileInput.current?.click()}>
              <Upload className="h-4 w-4" aria-hidden /> {item.hasFile ? 'Replace' : 'Upload'}
            </Button>
          </>
        )}
        {a.complete && (
          <Button size="sm" loading={busy === 'complete'} onClick={() => run('complete', () => onMove('complete'))}>
            <Check className="h-4 w-4" aria-hidden /> {item.status === 2 ? 'Accept' : 'Mark done'}
          </Button>
        )}
        {a.sendBack && <Button size="sm" variant="secondary" onClick={() => onMove('send-back')}><Undo2 className="h-4 w-4" aria-hidden /> Send back</Button>}
        {a.waive && <Button size="sm" variant="ghost" onClick={() => onMove('waive')}><X className="h-4 w-4" aria-hidden /> Not needed</Button>}
        {a.reopen && (
          <Button size="sm" variant="ghost" loading={busy === 'reopen'} onClick={() => run('reopen', () => onMove('reopen'))}>
            <RotateCcw className="h-4 w-4" aria-hidden /> Reopen
          </Button>
        )}
      </div>
    </li>
  );
}
