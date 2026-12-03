'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useRouter } from 'next/navigation';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useActiveCompanyRecord } from '@/features/company-setup/hooks/useCompanySetup';
import { currentMonth, monthRange } from '@/lib/dates';
import { periodLabel } from '../format';
import { useRefreshPayroll } from '../hooks/usePayroll';
import { runSchema, type RunForm } from '../schemas/payroll.schema';
import { payrollService as svc } from '../services/payroll.service';
import { PayrollMessages } from '@/features/payroll/messages';

/** Works out the payslips of one month and opens the run. Running a month again recalculates it. */
export function RunPayrollModal({ open, onOpenChange }: { open: boolean; onOpenChange: (v: boolean) => void }) {
  const router = useRouter();
  const refresh = useRefreshPayroll();
  const { data: company } = useActiveCompanyRecord();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<RunForm>({ resolver: zodResolver(runSchema) });
  useEffect(() => { if (open) { setFormError(null); reset({ month: currentMonth() }); } }, [open, reset]);

  const onSubmit = async (v: RunForm) => {
    setFormError(null);
    if (v.month > currentMonth()) { setError('month', { message: PayrollMessages.YouCannotRunPayrollFor }); return; }
    try {
      if (!company) throw new Error('The active company could not be loaded.');
      const { year, month } = monthRange(v.month);
      const run = await svc.createRun(company.id, month, year);
      const missing = run.employeesWithoutSalary ?? 0;
      toast.success(PayrollMessages.PayrollForCalculated(periodLabel(month, year)),
        missing > 0 ? PayrollMessages.NoSalaryAssignedAndGot(missing, missing === 1 ? 'employee has' : 'employees have') : undefined);
      await refresh();
      onOpenChange(false);
      router.push(`/app/payroll/runs/${run.id}`);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['month', 'periodMonth', 'periodYear']);
      if (ApiError.from(e).fieldErrors.some((f) => /^period/i.test(f.field ?? ''))) {
        setError('month', { message: ApiError.from(e).fieldErrors[0]!.message });
      }
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Run payroll"
      description="Works out a payslip for everyone employed in the month who has a salary assigned. You can check it before approving."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="run-form" loading={isSubmitting}>Calculate</Button></>}
    >
      <form id="run-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label="Month" htmlFor="run-month" error={errors.month?.message} hint="Running a month that is not approved yet calculates it again.">
          <Input id="run-month" type="month" max={currentMonth()} aria-invalid={!!errors.month} {...register('month')} />
        </Field>
      </form>
    </Modal>
  );
}
