'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { formatDays } from '../format';
import { useRefreshLeave } from '../hooks/useLeave';
import { allocationSchema, type AllocationForm } from '../schemas/leave.schema';
import { leaveService as svc } from '../services/leave.service';
import type { LeaveBalance } from '../types';
import { LeaveMessages } from '@/features/leave/messages';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };

/** Change how many days of one leave type an employee gets in a year. */
export function AllocationModal({ target, onOpenChange }: { target: { balance: LeaveBalance; employeeName: string } | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshLeave();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<AllocationForm>({ resolver: zodResolver(allocationSchema) });
  useEffect(() => { if (target) { setFormError(null); reset({ allocatedDays: target.balance.allocatedDays }); } }, [target, reset]);
  if (!target) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const { balance: b, employeeName } = target;

  const onSubmit = async (v: AllocationForm) => {
    setFormError(null);
    try {
      await svc.setAllocation(b.employeeId, b.leaveTypeId, b.year, v.allocatedDays);
      toast.success(LeaveMessages.AllocationSaved);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['allocatedDays']);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={`${b.leaveTypeName} for ${employeeName}`}
      description={`Days given for ${b.yearName || b.year}. Taken and waiting days stay as they are.`}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="allocation-form" loading={isSubmitting}>Save</Button></>}
    >
      <form id="allocation-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label="Days given" htmlFor="alloc-days" error={errors.allocatedDays?.message} hint={`${formatDays(b.usedDays)} taken, ${formatDays(b.pendingDays)} waiting for approval.`}>
          <Input id="alloc-days" type="number" min={0} max={366} step={0.5} aria-invalid={!!errors.allocatedDays} {...register('allocatedDays', num)} />
        </Field>
      </form>
    </Modal>
  );
}
