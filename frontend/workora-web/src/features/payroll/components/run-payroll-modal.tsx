'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import useSWR from 'swr';
import { Button } from '@workora/shared/components/ui/button';
import { RadioGroup } from '@workora/shared/components/ui/controls';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useActiveCompanyRecord } from '@/features/company-setup/hooks/useCompanySetup';
import { useActiveCompanyUuid } from '@/hooks/useActiveCompany';
import { currentMonth, monthRange } from '@/lib/dates';
import { keys } from '@/lib/swr-keys';
import { branchesLeft, scopeChoices, type RunScope } from '../coverage';
import { periodLabel } from '../format';
import { useRefreshPayroll } from '../hooks/usePayroll';
import { runSchema, type RunForm } from '../schemas/payroll.schema';
import { payrollService as svc } from '../services/payroll.service';
import { PayrollStatusBadge } from './payroll-status';
import { PayrollMessages } from '@/features/payroll/messages';

/** Starts the payroll of one month, for the whole company or one branch (FR-28.1), and opens the run; an existing run is opened to recalculate. */
export function RunPayrollModal({ open, onOpenChange }: { open: boolean; onOpenChange: (v: boolean) => void }) {
  const router = useRouter();
  const refresh = useRefreshPayroll();
  const companyUuid = useActiveCompanyUuid();
  const { data: company } = useActiveCompanyRecord();
  const [formError, setFormError] = useState<string | null>(null);
  const [scope, setScope] = useState<RunScope>('company');
  const [branchId, setBranchId] = useState('');
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<RunForm>({ resolver: zodResolver(runSchema) });
  useEffect(() => { if (open) { setFormError(null); setBranchId(''); reset({ month: currentMonth() }); } }, [open, reset]);

  const month = watch('month');
  const period = /^\d{4}-\d{2}$/.test(month ?? '') ? monthRange(month) : null;
  const coverage = useSWR(open && period ? keys.payrollCoverage(companyUuid, period.year, period.month) : null, () => svc.coverage(period!.year, period!.month));
  const choices = scopeChoices(coverage.data);
  const nothingLeft = !choices.company && (!choices.branch || branchesLeft(coverage.data).length === 0) && !!coverage.data;
  const left = branchesLeft(coverage.data);

  // Follow the month: a month already run one way only allows that way.
  useEffect(() => {
    if (!choices.company && choices.branch && scope === 'company') setScope('branch');
    if (!choices.branch && choices.company && scope === 'branch') setScope('company');
  }, [choices.company, choices.branch, scope]);

  const onSubmit = async (v: RunForm) => {
    setFormError(null);
    if (v.month > currentMonth()) { setError('month', { message: PayrollMessages.YouCannotRunPayrollFor }); return; }
    if (scope === 'branch' && !branchId) { setFormError('Choose the branch to run.'); return; }
    try {
      if (!company) throw new Error('The active company could not be loaded.');
      const { year, month: m } = monthRange(v.month);
      const run = await svc.createRun(company.id, m, year, scope === 'branch' ? Number(branchId) : null);
      const missing = run.employeesWithoutSalary ?? 0;
      const label = scope === 'branch' ? `${periodLabel(m, year)} · ${coverage.data?.branches.find((b) => b.branchId === Number(branchId))?.branchName ?? ''}` : periodLabel(m, year);
      toast.success(PayrollMessages.PayrollForCalculated(label),
        missing > 0 ? PayrollMessages.NoSalaryAssignedAndGot(missing, missing === 1 ? 'employee has' : 'employees have') : undefined);
      await Promise.all([refresh(), coverage.mutate()]);
      onOpenChange(false);
      router.push(`/app/payroll/runs/${run.id}`);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['month', 'periodMonth', 'periodYear']);
      const fe = ApiError.from(e).fieldErrors;
      if (fe.some((f) => /^period/i.test(f.field ?? ''))) setError('month', { message: fe[0]!.message });
      const branchError = fe.find((f) => /^branch/i.test(f.field ?? ''));
      setFormError(branchError?.message ?? (unmatched ? ApiError.from(e).message : null));
    }
  };

  const c = coverage.data;
  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Run payroll"
      description="Works out a payslip for everyone employed in the month who has a salary assigned. You can check it before approving."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="run-form" loading={isSubmitting} disabled={nothingLeft}>Calculate</Button></>}
    >
      <form id="run-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label="Month" htmlFor="run-month" error={errors.month?.message} hint="To calculate a month again, open its run.">
          <Input id="run-month" type="month" max={currentMonth()} aria-invalid={!!errors.month} {...register('month')} />
        </Field>
        <div>
          <p className="mb-1.5 text-sm font-medium text-slate-700 dark:text-slate-300">Who</p>
          <RadioGroup name="run-scope" label="Who" value={scope} onChange={setScope}
            options={[
              { value: 'company', label: 'Whole company', hint: 'One run for everyone.', disabled: !choices.company },
              { value: 'branch', label: 'One branch', hint: 'Run, check and approve each branch on its own.', disabled: !choices.branch },
            ]} />
          {choices.reason && <p className="mt-1.5 text-xs text-slate-500">{choices.reason}</p>}
        </div>
        {scope === 'branch' && (
          <Field label="Branch" htmlFor="run-branch">
            <Select id="run-branch" value={branchId} onChange={(e) => setBranchId(e.target.value)}>
              <option value="">Choose a branch</option>
              {(c?.branches ?? []).map((b) => (
                <option key={b.branchId} value={b.branchId} disabled={b.employeeCount === 0 || !!b.run}>
                  {b.branchName} · {b.employeeCount} {b.employeeCount === 1 ? 'person' : 'people'}{b.run ? ' · already has a run' : ''}
                </option>
              ))}
            </Select>
          </Field>
        )}
        {c && c.mode !== 'none' && (
          <div className="rounded-2xl bg-slate-900/[0.03] p-3 text-sm dark:bg-white/[0.04]">
            <p className="mb-2 text-xs font-medium text-slate-500">{period ? periodLabel(period.month, period.year) : ''} so far</p>
            {c.mode === 'company' && c.companyRun && (
              <p className="flex items-center gap-2">Whole company <PayrollStatusBadge status={c.companyRun.status} /> <Link className="ml-auto text-xs underline" href={`/app/payroll/runs/${c.companyRun.runId}`}>Open</Link></p>
            )}
            {c.mode === 'branches' && (
              <ul className="space-y-1.5">
                {c.branches.filter((b) => b.employeeCount > 0 || b.run).map((b) => (
                  <li key={b.branchId} className="flex items-center gap-2">
                    <span>{b.branchName}</span>
                    {b.run ? <PayrollStatusBadge status={b.run.status} /> : <span className="text-xs text-amber-700 dark:text-amber-300">Not run yet</span>}
                    {b.run && <Link className="ml-auto text-xs underline" href={`/app/payroll/runs/${b.run.runId}`}>Open</Link>}
                  </li>
                ))}
              </ul>
            )}
            {c.mode === 'branches' && left.length === 0 && <p className="mt-2 text-xs text-emerald-700 dark:text-emerald-300">Every branch with people has a run.</p>}
          </div>
        )}
        {c && c.employeesWithoutBranch > 0 && scope === 'branch' && (
          <p className="text-xs text-amber-700 dark:text-amber-300">
            {c.employeesWithoutBranch} {c.employeesWithoutBranch === 1 ? 'person has' : 'people have'} no branch and won’t be paid by branch runs. Give them a branch first, or run the whole company.
          </p>
        )}
      </form>
    </Modal>
  );
}
