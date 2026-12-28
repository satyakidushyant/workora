'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Alert, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshEmployees } from '@/features/employees/hooks/useEmployees';
import { localToday } from '@/lib/dates';
import { defaultMoveDate } from '../format';
import { useMoveOptions, useRefreshCompanyMoves } from '../hooks/useCompanyMoves';
import { CompanyMoveMessages as Msg } from '../messages';
import { moveSchema, type MoveForm } from '../schemas/move.schema';
import { companyMovesService as svc } from '../services/company-moves.service';

const fields = ['targetCompanyId', 'moveDate', 'departmentId', 'designationId', 'branchId', 'managerId', 'salaryStructureId', 'baseSalary', 'reason'] as const;
const numberOrNull = (v: unknown) => (v === '' || v == null ? null : Number(v));
/** A select's uuid value; the "Choose" option is ''. */
const ref = (v: unknown) => (v == null ? '' : String(v));
/** The same for an optional choice: null when nothing is chosen. */
const refOrNull = (v: unknown) => (v ? String(v) : null);

/** Moves an employee to another company of the organization: an exit here and a linked rehire there. */
export function MoveCompanyDialog({ employeeId, name, open, onOpenChange }: { employeeId: string; name: string; open: boolean; onOpenChange: (open: boolean) => void }) {
  const refreshEmployees = useRefreshEmployees();
  const refreshMoves = useRefreshCompanyMoves();
  const { data: options, isLoading } = useMoveOptions(employeeId, open);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, watch, setValue, setError, formState: { errors, isSubmitting } } =
    useForm<MoveForm>({ resolver: zodResolver(moveSchema) });
  const today = localToday();

  useEffect(() => {
    if (open && options) {
      const first = options.targets[0];
      reset({ targetCompanyId: first?.companyId ?? '', moveDate: first ? defaultMoveDate(today, first.earliestDate) : today, departmentId: '',
        designationId: '', branchId: '', managerId: null, salaryStructureId: null, baseSalary: null, reason: '' });
      setFormError(null);
    }
  }, [open, options, reset, today]);

  const target = options?.targets.find((t) => t.companyId === watch('targetCompanyId'));
  const departmentId = watch('departmentId');
  const designations = target?.designations.filter((d) => d.departmentId === departmentId) ?? [];
  const blocked = !!options && (options.blockers.length > 0 || options.targets.length === 0);

  const onSubmit = async (v: MoveForm) => {
    setFormError(null);
    try {
      const r = await svc.move(employeeId, v);
      toast.success(Msg.Moved(name, r.companyName, r.employeeCode));
      await Promise.all([refreshEmployees(), refreshMoves()]);
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  const clearPlacement = () => {
    for (const f of ['departmentId', 'designationId', 'branchId'] as const) setValue(f, '');
    setValue('managerId', null);
    setValue('salaryStructureId', null);
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.Title(name)} description={Msg.Description}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>{blocked ? Msg.Close : Msg.Cancel}</Button>
        {!blocked && <Button type="submit" form="move-company" loading={isSubmitting} disabled={!options}>{Msg.Move}</Button>}
      </>}>
      {isLoading || !options ? <div className="space-y-3">{[0, 1, 2].map((i) => <Skeleton key={i} className="h-10 w-full" />)}</div>
        : blocked ? (
          <Alert tone="warning" title={Msg.Blocked}>
            <ul className="mt-1 list-inside list-disc">{options.blockers.map((b) => <li key={b}>{b}</li>)}</ul>
          </Alert>
        ) : (
          <form id="move-company" className="grid gap-4 sm:grid-cols-2" onSubmit={handleSubmit(onSubmit)} noValidate>
            {formError && <div className="sm:col-span-2"><Alert tone="danger" title={formError} /></div>}
            <Field label={Msg.Company} htmlFor="mv-company" error={errors.targetCompanyId?.message}>
              <Select id="mv-company" {...register('targetCompanyId', { setValueAs: ref, onChange: clearPlacement })}>
                {options.targets.map((t) => <option key={t.companyId} value={t.companyId}>{t.name}</option>)}
              </Select>
            </Field>
            <Field label={Msg.MoveDate} htmlFor="mv-date" error={errors.moveDate?.message}
              hint={target?.lastPaidMonth ? Msg.DateHint(target.lastPaidMonth) : undefined}>
              <Input id="mv-date" type="date" min={target?.earliestDate} max={options.latestDate} aria-invalid={!!errors.moveDate} {...register('moveDate')} />
            </Field>
            <Field label={Msg.Department} htmlFor="mv-dept" error={errors.departmentId?.message}>
              <Select id="mv-dept" aria-invalid={!!errors.departmentId} {...register('departmentId', { setValueAs: ref, onChange: () => setValue('designationId', '') })}>
                <option value="">{Msg.Choose}</option>
                {target?.departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
              </Select>
            </Field>
            <Field label={Msg.Designation} htmlFor="mv-desig" error={errors.designationId?.message}>
              <Select id="mv-desig" aria-invalid={!!errors.designationId} {...register('designationId', { setValueAs: ref })}>
                <option value="">{Msg.Choose}</option>
                {designations.map((d) => <option key={d.id} value={d.id}>{d.title}</option>)}
              </Select>
            </Field>
            <Field label={Msg.Branch} htmlFor="mv-branch" error={errors.branchId?.message}>
              <Select id="mv-branch" aria-invalid={!!errors.branchId} {...register('branchId', { setValueAs: ref })}>
                <option value="">{Msg.Choose}</option>
                {target?.branches.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
              </Select>
            </Field>
            <Field label={Msg.Manager} htmlFor="mv-manager" error={errors.managerId?.message}>
              <Select id="mv-manager" {...register('managerId', { setValueAs: (v: unknown) => v || null })}>
                <option value="">{Msg.NoManager}</option>
                {target?.managers.map((m) => <option key={m.id} value={m.id}>{m.name}</option>)}
              </Select>
            </Field>
            <Field label={Msg.Structure} htmlFor="mv-structure" error={errors.salaryStructureId?.message}>
              <Select id="mv-structure" {...register('salaryStructureId', { setValueAs: refOrNull })}>
                <option value="">{Msg.NoSalary}</option>
                {target?.structures.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
              </Select>
            </Field>
            <Field label={Msg.BaseSalary} htmlFor="mv-basic" error={errors.baseSalary?.message}>
              <Input id="mv-basic" type="number" step={100} aria-invalid={!!errors.baseSalary} {...register('baseSalary', { setValueAs: numberOrNull })} />
            </Field>
            <Field label={Msg.Reason} htmlFor="mv-reason" error={errors.reason?.message} className="sm:col-span-2">
              <Textarea id="mv-reason" rows={2} aria-invalid={!!errors.reason} {...register('reason')} />
            </Field>
          </form>
        )}
    </Modal>
  );
}
