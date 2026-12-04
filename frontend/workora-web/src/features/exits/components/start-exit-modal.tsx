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
import { localToday } from '@/lib/dates';
import { addDays } from '../format';
import { useExitCandidates, useRefreshExits } from '../hooks/useExits';
import { ExitMessages as Msg, ExitTypeLabels } from '../messages';
import { startExitSchema, type StartExitForm } from '../schemas/exit.schema';
import { exitsService as svc } from '../services/exits.service';

const fields = ['employeeId', 'type', 'lastWorkingDay', 'reason'] as const;

/** HR starts an exit for an employee: a resignation received another way, or a termination. */
export function StartExitModal({ open, onOpenChange }: { open: boolean; onOpenChange: (open: boolean) => void }) {
  const refresh = useRefreshExits();
  const { data: people, isLoading } = useExitCandidates(open);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } =
    useForm<StartExitForm>({ resolver: zodResolver(startExitSchema) });
  const today = localToday();

  useEffect(() => {
    if (open) {
      reset({ employeeId: 0, type: 1, lastWorkingDay: addDays(today, 30), reason: '' });
      setFormError(null);
    }
  }, [open, reset, today]);

  const onSubmit = async (v: StartExitForm) => {
    setFormError(null);
    try {
      await svc.start(v);
      toast.success(Msg.Started);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={Msg.StartTitle} description={Msg.StartDescription}
      footer={<>
        <Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button>
        <Button type="submit" form="start-exit" loading={isSubmitting} disabled={!people || people.length === 0}>{Msg.Start}</Button>
      </>}>
      {isLoading || !people ? <div className="space-y-3">{[0, 1, 2].map((i) => <Skeleton key={i} className="h-10 w-full" />)}</div>
        : people.length === 0 ? <p className="text-sm text-slate-600 dark:text-slate-400">{Msg.NobodyToStart}</p>
        : (
          <form id="start-exit" className="space-y-4" onSubmit={handleSubmit(onSubmit)} noValidate>
            {formError && <Alert tone="danger" title={formError} />}
            <Field label={Msg.Employee} htmlFor="ex-employee" error={errors.employeeId?.message}>
              <Select id="ex-employee" aria-invalid={!!errors.employeeId} {...register('employeeId', { valueAsNumber: true })}>
                <option value={0}>{Msg.ChooseEmployee}</option>
                {people.map((p) => (
                  <option key={p.employeeId} value={p.employeeId} disabled={p.hasOpenExit}>
                    {p.name} ({p.employeeCode}){p.hasOpenExit ? ` · ${Msg.HasOpen}` : ''}
                  </option>
                ))}
              </Select>
            </Field>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={Msg.Type} htmlFor="ex-type">
                <Select id="ex-type" {...register('type', { valueAsNumber: true })}>
                  <option value={1}>{ExitTypeLabels[1]}</option>
                  <option value={2}>{ExitTypeLabels[2]}</option>
                </Select>
              </Field>
              <Field label={Msg.LastDay} htmlFor="ex-lastday" error={errors.lastWorkingDay?.message}>
                <Input id="ex-lastday" type="date" aria-invalid={!!errors.lastWorkingDay} {...register('lastWorkingDay')} />
              </Field>
            </div>
            <Field label={Msg.Reason} htmlFor="ex-reason" error={errors.reason?.message}>
              <Textarea id="ex-reason" rows={2} aria-invalid={!!errors.reason} {...register('reason')} />
            </Field>
          </form>
        )}
    </Modal>
  );
}
