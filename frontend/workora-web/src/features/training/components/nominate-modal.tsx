'use client';

import { useEffect, useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Alert, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { TrainingMessages } from '@/features/training/messages';
import { useRefreshTraining, useTrainingNominees } from '../hooks/useTraining';
import { nominateSchema } from '../schemas/training.schema';
import { trainingService as svc } from '../services/training.service';
import type { TrainingProgram } from '../types';

/**
 * Nominates employees for a program. HR may pick anyone or a whole department;
 * a manager is offered only their own reports (the server decides who is offered).
 */
export function NominateModal({ program, canPickDepartment, open, onOpenChange }: {
  program: TrainingProgram; canPickDepartment: boolean; open: boolean; onOpenChange: (v: boolean) => void;
}) {
  const refresh = useRefreshTraining();
  const [search, setSearch] = useState('');
  const [chosen, setChosen] = useState<Map<number, string>>(new Map());
  const [departmentId, setDepartmentId] = useState(0);
  const [problem, setProblem] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const { data: people, error, isLoading } = useTrainingNominees(program.id, searchTerm, open);

  useEffect(() => {
    if (open) { setSearch(''); setChosen(new Map()); setDepartmentId(0); setProblem(null); }
  }, [open]);

  const toggle = (id: number, name: string) => setChosen((prev) => {
    const next = new Map(prev);
    if (next.has(id)) next.delete(id); else next.set(id, name);
    return next;
  });

  const submit = async () => {
    const v = { employeeIds: [...chosen.keys()], departmentId };
    const check = nominateSchema.safeParse(v);
    if (!check.success) { setProblem(check.error.issues[0]?.message ?? TrainingMessages.ChooseWho); return; }
    setProblem(null);
    setBusy(true);
    try {
      const result = await svc.nominate(program.id, v.employeeIds, v.departmentId || null);
      toast.success(TrainingMessages.Nominated(result.program.enrolled - program.enrolled));
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setProblem(ApiError.from(e).message);
    } finally {
      setBusy(false);
    }
  };

  const seats = program.seatsLeft == null ? null : program.seatsLeft === 1 ? '1 seat is left.' : `${program.seatsLeft} seats are left.`;

  return (
    <Modal open={open} onOpenChange={onOpenChange} wide title={`Nominate for ${program.title}`}
      description={[canPickDepartment ? 'Choose people, a whole department, or both.' : 'You can nominate the people who report to you.', seats].filter(Boolean).join(' ')}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button>
        <Button loading={busy} onClick={submit}>Nominate{chosen.size > 0 ? ` ${chosen.size}` : ''}</Button>
      </>}>
      <div className="space-y-4">
        {problem && <Alert tone="danger" title={problem} />}
        {canPickDepartment && (
          <DepartmentField value={departmentId} onChange={setDepartmentId} />
        )}
        <Field label="People" htmlFor="tn-search">
          <Input id="tn-search" placeholder="Search by name or code" value={search} onChange={(e) => setSearch(e.target.value)} />
        </Field>
        {error ? <Alert tone="danger" title={ApiError.from(error).message} />
          : isLoading && !people ? <Skeleton className="h-32" />
          : !people?.length ? <p className="text-sm text-slate-500">{searchTerm ? 'Nobody matches this search.' : 'There is nobody you can nominate.'}</p>
          : (
            <ul className="max-h-72 divide-y divide-slate-200 overflow-y-auto rounded-lg border border-slate-200 dark:divide-slate-800 dark:border-slate-800">
              {people.map((p) => (
                <li key={p.employeeId}>
                  <label className="flex cursor-pointer items-center gap-3 px-3 py-2 text-sm has-[:disabled]:cursor-default">
                    <input type="checkbox" className="h-4 w-4 rounded border-slate-300" disabled={p.enrolled}
                      checked={p.enrolled || chosen.has(p.employeeId)} onChange={() => toggle(p.employeeId, p.name)} />
                    <span className="min-w-0 flex-1">
                      <span className="font-medium text-slate-900 dark:text-slate-100">{p.name}</span>
                      <span className="ml-2 text-xs text-slate-500">{p.employeeCode}{p.departmentName ? ` · ${p.departmentName}` : ''}</span>
                    </span>
                    {p.enrolled && <span className="text-xs text-slate-500">Enrolled</span>}
                  </label>
                </li>
              ))}
            </ul>
          )}
        {chosen.size > 0 && (
          <p className="text-sm text-slate-600 dark:text-slate-300">Chosen: {[...chosen.values()].join(', ')}</p>
        )}
      </div>
    </Modal>
  );
}

/** HR only: departments are not listed for managers. */
function DepartmentField({ value, onChange }: { value: number; onChange: (v: number) => void }) {
  const { data: departments } = useLookup('departments');
  return (
    <Field label="Whole department" htmlFor="tn-dept" hint="Everyone in it who has not left and is not enrolled yet.">
      <Select id="tn-dept" value={value} onChange={(e) => onChange(Number(e.target.value))}>
        <option value={0}>No department</option>
        {(departments ?? []).map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
      </Select>
    </Field>
  );
}
