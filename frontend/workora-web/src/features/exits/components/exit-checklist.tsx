'use client';

import { useState } from 'react';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { ApiError } from '@workora/shared/lib/api-error';
import { useRefreshExits } from '../hooks/useExits';
import { ExitAreaLabels, ExitMessages as Msg } from '../messages';
import { exitsService as svc } from '../services/exits.service';
import type { EmployeeExit } from '../types';

/** The clearance steps; a step the caller may tick has a checkbox. */
export function ExitChecklist({ exit }: { exit: EmployeeExit }) {
  const refresh = useRefreshExits();
  const [busy, setBusy] = useState<number | null>(null);

  const toggle = async (itemId: number, done: boolean) => {
    setBusy(itemId);
    try {
      await svc.markItem(exit.id, itemId, done);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  return (
    <ul className="divide-y divide-slate-100 rounded-lg border border-slate-200 dark:divide-slate-800 dark:border-slate-800">
      {exit.items.map((i) => (
        <li key={i.id} className="flex items-start gap-3 px-3 py-2 text-sm">
          <input id={`exit-step-${i.id}`} type="checkbox" className="mt-0.5 h-4 w-4 rounded border-slate-300"
            checked={i.isDone} disabled={!i.canTick || busy !== null} onChange={(e) => toggle(i.id, e.target.checked)} />
          <label htmlFor={`exit-step-${i.id}`} className="flex-1">
            <span className={i.isDone ? 'text-slate-500 line-through' : 'text-slate-900 dark:text-slate-100'}>{i.title}</span>
            <span className="ml-2 text-xs text-slate-500">{ExitAreaLabels[i.area]}</span>
            {i.isDone && i.doneByName && i.doneAt && (
              <span className="block text-xs text-slate-500">{Msg.DoneBy(i.doneByName, formatDate(i.doneAt.slice(0, 10)))}{i.note ? `: ${i.note}` : ''}</span>
            )}
          </label>
        </li>
      ))}
    </ul>
  );
}
