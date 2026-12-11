'use client';

import { Minus, Plus, Trash2, X } from 'lucide-react';
import { useEffect, useMemo, useRef, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { employeesService } from '@/features/employees/services/employees.service';
import { localToday, shiftDate } from '@/lib/dates';
import { useRefreshRotations } from '../hooks/useRotations';
import { useShiftOptions } from '../hooks/useShifts';
import { ShiftMessages } from '../messages';
import { blocksToDays, cycleProblem, daysToBlocks, MAX_CYCLE_DAYS, upcoming, type RotationBlock } from '../rotation';
import { rotationsService } from '../services/rotations.service';
import { formatShiftTimes } from '../time';
import type { Rotation, RotationMember } from '../types';
import { CycleStrip, shiftTone } from './rotation-chips';

function useShiftCodes() {
  const { data } = useShiftOptions();
  const shifts = data?.items;
  const codeOf = useMemo(() => {
    const byId = new Map((shifts ?? []).map((s) => [s.id, s.code]));
    return (id: number) => byId.get(id) ?? '?';
  }, [shifts]);
  return { shifts, codeOf };
}

/** Create a rotation, or edit one. Its days are locked while people are on it. */
export function RotationModal({ open, rotation, onOpenChange }: { open: boolean; rotation: Rotation | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshRotations();
  const { shifts, codeOf } = useShiftCodes();
  const active = shifts?.filter((s) => s.isActive) ?? [];
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [blocks, setBlocks] = useState<RotationBlock[]>([]);
  const [errors, setErrors] = useState<{ name?: string; days?: string; form?: string }>({});
  const [busy, setBusy] = useState(false);
  const locked = !!rotation && rotation.employees > 0;

  useEffect(() => {
    if (!open) return;
    setErrors({});
    setName(rotation?.name ?? '');
    setDescription(rotation?.description ?? '');
    setBlocks(rotation ? daysToBlocks(rotation.days.map((d) => d.shiftId)) : []);
  }, [open, rotation]);

  // A new rotation starts with the first shift for five days and two days off.
  useEffect(() => {
    if (open && !rotation && blocks.length === 0 && active[0]) setBlocks([{ shiftId: active[0].id, count: 5 }, { shiftId: null, count: 2 }]);
  }, [open, rotation, blocks.length, active]);

  const days = blocksToDays(blocks);
  const setBlock = (i: number, b: Partial<RotationBlock>) => setBlocks((all) => all.map((x, j) => (j === i ? { ...x, ...b } : x)));

  const submit = async () => {
    const next: typeof errors = {};
    if (!name.trim()) next.name = ShiftMessages.EnterRotationName;
    const problem = cycleProblem(days);
    if (problem && !locked) next.days = problem;
    setErrors(next);
    if (next.name || next.days) return;
    setBusy(true);
    try {
      const input = { name: name.trim(), description: description.trim() || null, days };
      if (rotation) {
        await rotationsService.update(rotation.uuid, input);
        toast.success(ShiftMessages.RotationSaved);
      } else {
        await rotationsService.create(input);
        toast.success(ShiftMessages.RotationCreated);
      }
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const err = ApiError.from(e);
      const field = (name: string) => err.fieldErrors.find((f) => f.field?.toLowerCase() === name)?.message;
      setErrors({ name: field('name'), days: field('days'), form: err.message });
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} wide title={rotation ? `Edit ${rotation.name}` : 'New rotation'}
      description="A cycle of shifts and days off that repeats. People on it work the cycle from the day you choose, and their days off come from it."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button onClick={submit} loading={busy}>{rotation ? 'Save' : 'Create rotation'}</Button></>}>
      <div className="grid gap-4 sm:grid-cols-2">
        {errors.form && !errors.name && !errors.days && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{errors.form}</p>}
        <Field label="Name" htmlFor="r-name" error={errors.name}><Input id="r-name" value={name} maxLength={100} aria-invalid={!!errors.name} onChange={(e) => setName(e.target.value)} placeholder="Plant A three-shift" /></Field>
        <Field label="Description (optional)" htmlFor="r-desc"><Textarea id="r-desc" value={description} maxLength={500} rows={1} onChange={(e) => setDescription(e.target.value)} /></Field>
        <fieldset className="sm:col-span-2" disabled={locked} aria-describedby={locked ? 'r-locked' : undefined}>
          <legend className="mb-2 text-sm font-medium text-slate-700 dark:text-slate-300">Cycle · {days.length} day{days.length === 1 ? '' : 's'}</legend>
          {locked && <p id="r-locked" className="mb-3 rounded-2xl bg-brand-100/70 px-3 py-2 text-sm text-slate-800 dark:bg-brand-950 dark:text-brand-200">{rotation!.employees} {rotation!.employees === 1 ? 'person is' : 'people are'} on this rotation, so its days can’t change. Their days off depend on them; create a new rotation for a different cycle.</p>}
          {active.length === 0 && <p className="mb-3 text-sm text-slate-500">Add a shift on the Shifts tab first.</p>}
          <ul className="space-y-2">
            {blocks.map((b, i) => (
              <li key={i} className="flex flex-wrap items-center gap-2">
                <div className="flex items-center gap-1">
                  <Button type="button" size="icon" variant="ghost" aria-label="One day fewer" onClick={() => setBlock(i, { count: Math.max(1, b.count - 1) })}><Minus className="h-4 w-4" /></Button>
                  <Input type="number" min={1} max={MAX_CYCLE_DAYS} value={b.count} aria-label={`Days in part ${i + 1}`} className="w-16 text-center"
                    onChange={(e) => setBlock(i, { count: Math.min(MAX_CYCLE_DAYS, Math.max(1, Number(e.target.value) || 1)) })} />
                  <Button type="button" size="icon" variant="ghost" aria-label="One day more" onClick={() => setBlock(i, { count: Math.min(MAX_CYCLE_DAYS, b.count + 1) })}><Plus className="h-4 w-4" /></Button>
                </div>
                <span className="text-sm text-slate-500">day{b.count === 1 ? '' : 's'} of</span>
                <Select aria-label={`Shift in part ${i + 1}`} className="w-auto min-w-48" value={b.shiftId ?? ''}
                  onChange={(e) => setBlock(i, { shiftId: e.target.value === '' ? null : Number(e.target.value) })}>
                  <option value="">Day off</option>
                  {active.map((s) => <option key={s.id} value={s.id}>{s.name} ({s.code}) · {formatShiftTimes(s)}</option>)}
                </Select>
                <span className={`h-3 w-3 rounded-full ${shiftTone(b.shiftId, shifts)}`} aria-hidden />
                <Button type="button" size="icon" variant="ghost" aria-label={`Remove part ${i + 1}`} onClick={() => setBlocks((all) => all.filter((_, j) => j !== i))}><X className="h-4 w-4" /></Button>
              </li>
            ))}
          </ul>
          <div className="mt-3 flex flex-wrap gap-2">
            <Button type="button" size="sm" variant="secondary" disabled={!active[0]} onClick={() => setBlocks((all) => [...all, { shiftId: active[0]?.id ?? null, count: 1 }])}><Plus className="h-4 w-4" /> Add shift days</Button>
            <Button type="button" size="sm" variant="secondary" onClick={() => setBlocks((all) => [...all, { shiftId: null, count: 1 }])}><Plus className="h-4 w-4" /> Add days off</Button>
          </div>
          {days.length > 0 && <div className="mt-4"><CycleStrip days={days} shifts={shifts} codeOf={codeOf} /></div>}
          {errors.days && <p role="alert" className="mt-2 text-xs text-red-600">{errors.days}</p>}
        </fieldset>
      </div>
    </Modal>
  );
}

/** Current employees (active, probation, on leave) of a department; up to 500. */
async function departmentEmployees(departmentId: number): Promise<{ id: number; label: string }[]> {
  const out: { id: number; label: string }[] = [];
  for (let page = 1; page <= 5; page++) {
    const res = await employeesService.list({ pageNumber: page, pageSize: 100, departmentId });
    out.push(...res.items.filter((e) => e.employmentStatus <= 3).map((e) => ({ id: e.id, label: `${e.firstName} ${e.lastName}` })));
    if (page * 100 >= res.totalCount) break;
  }
  return out;
}

/** Put people on a rotation from a date, starting at a chosen day of the cycle. */
export function AssignRotationModal({ rotation, onOpenChange }: { rotation: Rotation | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshRotations();
  const { shifts, codeOf } = useShiftCodes();
  const { data: departments } = useLookup('departments');
  const [target, setTarget] = useState<'people' | 'department'>('people');
  const [people, setPeople] = useState<{ id: number; label: string }[]>([]);
  const pickLabel = useRef('');
  const [departmentId, setDepartmentId] = useState<number | null>(null);
  const [startDate, setStartDate] = useState(localToday());
  const [startDay, setStartDay] = useState(1);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!rotation) return;
    setTarget('people'); setPeople([]); setDepartmentId(null);
    setStartDate(shiftDate(localToday(), 1)); setStartDay(1); setError(null);
  }, [rotation]);

  const days = rotation?.days.map((d) => d.shiftId) ?? [];
  const preview = rotation ? upcoming(days, startDate || localToday(), startDay, Math.min(14, Math.max(7, days.length))) : [];

  // The picker reports the chosen option's text just before its id; each choice is added to the list and the picker clears.
  const addPick = (id: number | null) => {
    if (id && !people.some((p) => p.id === id)) setPeople((all) => [...all, { id, label: pickLabel.current || `Employee ${id}` }]);
  };

  const submit = async () => {
    if (!rotation) return;
    setError(null);
    setBusy(true);
    try {
      const ids = target === 'people' ? people.map((p) => p.id) : departmentId ? (await departmentEmployees(departmentId)).map((p) => p.id) : [];
      if (ids.length === 0) {
        setError(target === 'department' && departmentId ? ShiftMessages.ThisDepartmentHasNoCurrent : ShiftMessages.ChooseSomeone);
        return;
      }
      const res = await rotationsService.assign(rotation.uuid, { employeeIds: ids, startDate, startDay });
      toast.success(ShiftMessages.RotationAssigned(res.assigned, formatDate(res.filledUntil)));
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={!!rotation} onOpenChange={onOpenChange} wide title={rotation ? `Put people on ${rotation.name}` : 'Assign rotation'}
      description="From the start date their shifts and days off follow the cycle. It replaces their current shift and any other rotation from that day."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button onClick={submit} loading={busy}>Assign</Button></>}>
      <div className="grid gap-4 sm:grid-cols-2">
        {error && <p role="alert" className="text-sm text-red-600 sm:col-span-2">{error}</p>}
        <fieldset className="sm:col-span-2">
          <legend className="mb-1.5 text-sm font-medium text-slate-700 dark:text-slate-300">Who</legend>
          <div className="flex gap-4 text-sm">
            <label className="flex items-center gap-2"><input type="radio" checked={target === 'people'} onChange={() => setTarget('people')} /> Choose employees</label>
            <label className="flex items-center gap-2"><input type="radio" checked={target === 'department'} onChange={() => setTarget('department')} /> Everyone in a department</label>
          </div>
        </fieldset>
        {target === 'people' ? (
          <div className="sm:col-span-2">
            <Field label="Add an employee" htmlFor="ra-emp">
              <EmployeePicker id="ra-emp" value={null} onLabel={(l) => { pickLabel.current = l ?? ''; }} onChange={addPick} />
            </Field>
            {people.length > 0 && (
              <ul className="mt-2 flex flex-wrap gap-1.5" aria-label="Chosen employees">
                {people.map((p) => (
                  <li key={p.id} className="glass-thin flex items-center gap-1 rounded-full py-1 pl-3 pr-1 text-sm">
                    {p.label}
                    <button type="button" className="rounded-full p-1 hover:bg-slate-900/10" aria-label={`Remove ${p.label}`} onClick={() => setPeople((all) => all.filter((x) => x.id !== p.id))}><Trash2 className="h-3.5 w-3.5" /></button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        ) : (
          <Field label="Department" htmlFor="ra-dept" className="sm:col-span-2">
            <Select id="ra-dept" value={departmentId ?? ''} onChange={(e) => setDepartmentId(e.target.value ? Number(e.target.value) : null)}>
              <option value="">Choose a department</option>
              {departments?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
            </Select>
          </Field>
        )}
        <Field label="Start date" htmlFor="ra-from"><Input id="ra-from" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} /></Field>
        <Field label="Start on cycle day" htmlFor="ra-day" hint="Give teams different start days so they take turns.">
          <Select id="ra-day" value={startDay} onChange={(e) => setStartDay(Number(e.target.value))}>
            {days.map((d, i) => <option key={i} value={i + 1}>Day {i + 1} · {d === null ? 'Off' : codeOf(d)}</option>)}
          </Select>
        </Field>
        {rotation && startDate && (
          <div className="sm:col-span-2">
            <p className="mb-2 text-sm text-slate-600 dark:text-slate-400">The first {preview.length} days</p>
            <ol className="flex flex-wrap gap-1.5">
              {preview.map((p) => (
                <li key={p.date} className="flex w-12 flex-col items-center gap-1 text-[10px] text-slate-500">
                  <span>{formatDate(p.date, 'EEE d')}</span>
                  <span className={`flex h-8 w-full items-center justify-center rounded-full text-xs font-medium ${shiftTone(p.shiftId, shifts)}`}>{p.shiftId === null ? 'Off' : codeOf(p.shiftId)}</span>
                </li>
              ))}
            </ol>
          </div>
        )}
      </div>
    </Modal>
  );
}

/** Take someone off a rotation after a chosen day. */
export function EndRotationModal({ member, onOpenChange }: { member: RotationMember | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshRotations();
  const [date, setDate] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const earliest = member ? shiftDate(member.startDate, -1) : '';

  useEffect(() => {
    if (!member) return;
    setError(null);
    const today = localToday();
    setDate(today < member.startDate ? earliest : today);
  }, [member, earliest]);

  const submit = async () => {
    if (!member) return;
    if (!date) return setError('Choose the last day.');
    if (date < earliest) return setError(`Choose ${formatDate(earliest)} or later.`);
    setBusy(true);
    try {
      await rotationsService.end(member.id, date);
      toast.success(ShiftMessages.RotationEnded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={!!member} onOpenChange={onOpenChange} title={member ? `End the rotation for ${member.employeeName}` : 'End rotation'}
      description="They follow the rotation up to and including the last day. After it they have no shift until you assign one, and the branch weekly off applies again."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button onClick={submit} loading={busy}>End rotation</Button></>}>
      <Field label="Last day" htmlFor="re-date" error={error ?? undefined} hint={member && date < member.startDate ? 'Before the start date: the rotation is cancelled.' : undefined}>
        <Input id="re-date" type="date" value={date} min={earliest} aria-invalid={!!error} onChange={(e) => setDate(e.target.value)} />
      </Field>
    </Modal>
  );
}
