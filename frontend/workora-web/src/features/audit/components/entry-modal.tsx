'use client';

import { History } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Modal } from '@workora/shared/components/ui/modal';
import { actionLabel, actionTone, browserOf, recordNumber, shown, shownChange, when, words } from '../format';
import { AuditMessages as Msg } from '../messages';
import type { AuditEntry } from '../types';

/** One audit entry: who, when, from where and each field before and after. */
export function EntryModal({ entry, onOpenChange, onHistory }: {
  entry: AuditEntry | null;
  onOpenChange: (open: boolean) => void;
  /** Shows the record's whole history; left out where the history is already shown. */
  onHistory?: (entityName: string, entityId: string) => void;
}) {
  const showOld = entry ? entry.changes.some((c) => c.old != null) : false;
  const showNew = entry ? entry.changes.some((c) => c.new != null) : false;
  return (
    <Modal open={!!entry} onOpenChange={onOpenChange} wide
      title={entry ? `${actionLabel(entry.action)} · ${words(entry.entityName)}${recordNumber(entry.entityId) ? ` ${recordNumber(entry.entityId)}` : ''}` : ''}
      description={entry ? `${when(entry.at)} · ${entry.actorEmail ?? Msg.System}` : undefined}
      footer={entry?.entityId && onHistory ? (
        <Button variant="secondary" onClick={() => onHistory(entry.entityName, entry.entityId!)}><History className="h-4 w-4" aria-hidden /> {Msg.RecordHistory}</Button>
      ) : undefined}>
      {entry && (
        <>
          <dl className="mb-4 grid grid-cols-2 gap-3 text-sm sm:grid-cols-4">
            <div><dt className="text-slate-500">{Msg.Action}</dt><dd><Badge tone={actionTone(entry.action)}>{actionLabel(entry.action)}</Badge></dd></div>
            <div><dt className="text-slate-500">{Msg.By}</dt><dd className="break-all">{entry.actorEmail ?? Msg.System}
              {entry.viaSupport && <Badge tone="warning" className="ml-1">{Msg.Support}</Badge>}</dd></div>
            <div><dt className="text-slate-500">{Msg.IpAddress}</dt><dd className="tabular-nums">{shown(entry.ipAddress)}</dd></div>
            <div><dt className="text-slate-500">{Msg.Browser}</dt><dd title={entry.userAgent ?? undefined}>{browserOf(entry.userAgent)}</dd></div>
          </dl>
          {entry.viaSupport && <p className="mb-4 text-sm text-amber-700 dark:text-amber-300">{Msg.SupportHint}</p>}
          {entry.changes.length === 0 ? (
            <p className="text-sm text-slate-500">{Msg.NoFields}</p>
          ) : (
            <div className="overflow-x-auto rounded-lg border border-slate-200 dark:border-slate-800">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 text-xs text-slate-500 dark:bg-slate-800/50">
                  <tr>
                    <th scope="col" className="px-3 py-2 font-medium">{Msg.Field}</th>
                    {showOld && <th scope="col" className="px-3 py-2 font-medium">{Msg.Before}</th>}
                    {showNew && <th scope="col" className="px-3 py-2 font-medium">{Msg.After}</th>}
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
                  {entry.changes.map((c) => (
                    <tr key={c.field}>
                      <th scope="row" className="whitespace-nowrap px-3 py-2 font-medium text-slate-700 dark:text-slate-300">{words(c.field)}</th>
                      {showOld && <td className="break-all px-3 py-2 text-slate-500">{shownChange(c).old}</td>}
                      {showNew && <td className="break-all px-3 py-2 text-slate-900 dark:text-slate-100">{shownChange(c).new}</td>}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}
    </Modal>
  );
}
