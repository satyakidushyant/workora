'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { useRefreshHolidays } from '../hooks/useHolidays';
import { HolidayMessages as Msg } from '../messages';
import { weeklyOffPolicySchema } from '../schemas/holiday.schema';
import { holidaysService as svc } from '../services/holidays.service';
import type { WeeklyOffPolicy } from '../types';
import { alternateSaturdaysFor, WeeklyDaysFields } from './weekly-days-fields';

/** Add a weekly-off policy (target 'new') or edit one; null closes. */
export function WeeklyOffPolicyModal({ target, onOpenChange }: { target: WeeklyOffPolicy | 'new' | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshHolidays();
  const { data: allBranches } = useLookup('branches');
  const editing = target && target !== 'new' ? target : null;
  const [name, setName] = useState('');
  const [days, setDays] = useState<number[]>([0]);
  const [alternate, setAlternate] = useState(false);
  const [branchIds, setBranchIds] = useState<string[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [nameError, setNameError] = useState<string | null>(null);

  useEffect(() => {
    if (!target) return;
    setName(editing?.name ?? '');
    setDays(editing?.days ?? [0]);
    setAlternate(editing?.alternateSaturdays ?? false);
    setBranchIds(editing?.branches.map((b) => b.id) ?? []);
    setError(null);
    setNameError(null);
  }, [target, editing]);

  const toggleBranch = (id: string) => setBranchIds((list) => (list.includes(id) ? list.filter((x) => x !== id) : [...list, id]));

  const save = async () => {
    const parsed = weeklyOffPolicySchema.safeParse({ name, days, alternateSaturdays: alternateSaturdaysFor(days, alternate), branchIds });
    if (!parsed.success) {
      const issue = parsed.error.issues[0];
      if (issue?.path[0] === 'name') setNameError(issue.message);
      else setError(issue?.message ?? null);
      return;
    }

    setBusy(true);
    setError(null);
    setNameError(null);
    try {
      if (editing) await svc.updatePolicy(editing.id, parsed.data);
      else await svc.createPolicy(parsed.data);
      toast.success(editing ? Msg.PolicySaved : Msg.PolicyAdded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const err = ApiError.from(e);
      const nameIssue = err.fieldErrors?.find((f) => f.field.toLowerCase() === 'name');
      if (nameIssue) setNameError(nameIssue.message);
      else setError(err.message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={!!target} onOpenChange={onOpenChange} title={editing ? Msg.EditPolicyTitle(editing.name) : Msg.AddPolicyTitle} description={Msg.PolicyHelp}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button loading={busy} onClick={save}>{Msg.Save}</Button></>}>
      <div className="space-y-4">
        {error && <p role="alert" className="text-sm text-red-600">{error}</p>}
        <Field label={Msg.PolicyName} htmlFor="wop-name" error={nameError ?? undefined}>
          <Input id="wop-name" maxLength={100} aria-invalid={!!nameError} value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <div className="space-y-3">
          <WeeklyDaysFields days={days} alternate={alternate} onDaysChange={setDays} onAlternateChange={setAlternate} />
        </div>
        <fieldset>
          <legend className="mb-2 text-sm font-medium text-slate-700 dark:text-slate-300">{Msg.PolicyBranches}</legend>
          <div className="grid grid-cols-2 gap-2">
            {(allBranches ?? []).map((b) => <Checkbox key={b.id} label={b.name} checked={branchIds.includes(b.id)} onChange={() => toggleBranch(b.id)} />)}
          </div>
        </fieldset>
      </div>
    </Modal>
  );
}
