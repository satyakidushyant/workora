'use client';

import { useEffect, useMemo, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { parseImport } from '../format';
import { useRefreshHolidays } from '../hooks/useHolidays';
import { HolidayMessages as Msg } from '../messages';
import { holidaysService as svc } from '../services/holidays.service';
import type { HolidayImportResult } from '../types';
import { BranchSelect } from './branch-select';

const MaxImport = 100;

/** Paste a list of holidays; clashes are skipped and listed. */
export function ImportModal({ open, onOpenChange, branchId: initialBranch }: { open: boolean; onOpenChange: (v: boolean) => void; branchId: number | null }) {
  const refresh = useRefreshHolidays();
  const [text, setText] = useState('');
  const [branchId, setBranchId] = useState<number | null>(initialBranch);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<HolidayImportResult | null>(null);
  useEffect(() => { if (open) { setText(''); setBranchId(initialBranch); setError(null); setResult(null); } }, [open, initialBranch]);
  const parsed = useMemo(() => parseImport(text), [text]);
  const problem = parsed.errors[0] ?? (parsed.items.length > MaxImport ? Msg.ImportTooMany : null);

  const run = async () => {
    if (!parsed.items.length) { setError(Msg.ImportNothing); return; }
    setBusy(true);
    setError(null);
    try {
      const r = await svc.import(parsed.items.map((i) => ({ ...i, branchId, description: null })));
      toast.success(Msg.ImportDone(r.added, r.skipped.length));
      await refresh();
      if (r.skipped.length) setResult(r);
      else onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  if (result) {
    return (
      <Modal open={open} onOpenChange={onOpenChange} title={Msg.ImportDone(result.added, result.skipped.length)}
        footer={<Button onClick={() => onOpenChange(false)}>{Msg.Close}</Button>}>
        <p className="mb-2 text-sm font-medium text-slate-700 dark:text-slate-300">{Msg.Skipped}</p>
        <ul className="max-h-72 space-y-2 overflow-y-auto text-sm">
          {result.skipped.map((s, i) => (
            <li key={i}><span className="font-medium text-slate-900 dark:text-slate-100">{formatDate(s.date)} · {s.name}</span>
              <span className="block text-slate-500">{s.reason}</span></li>
          ))}
        </ul>
      </Modal>
    );
  }

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.ImportTitle} description={Msg.ImportHelp}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button loading={busy} disabled={!!problem || !parsed.items.length} onClick={run}>{Msg.ImportReady(parsed.items.length)}</Button></>}>
      <div className="space-y-4">
        {error && <p role="alert" className="text-sm text-red-600">{error}</p>}
        <Field label={Msg.ImportFor} htmlFor="hol-import-branch">
          <BranchSelect id="hol-import-branch" value={branchId} onChange={setBranchId} allLabel={Msg.WholeCompany} />
        </Field>
        <Field label={Msg.Title} htmlFor="hol-import-text" error={problem ?? undefined}>
          <Textarea id="hol-import-text" rows={8} value={text} onChange={(e) => setText(e.target.value)} placeholder={Msg.ImportPlaceholder}
            aria-invalid={!!problem} className="font-mono text-sm" />
        </Field>
      </div>
    </Modal>
  );
}
