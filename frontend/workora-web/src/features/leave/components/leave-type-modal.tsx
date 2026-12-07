'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useActiveCompanyRecord } from '@/features/company-setup/hooks/useCompanySetup';
import { useRefreshLeave } from '../hooks/useLeave';
import { leaveTypeSchema, type LeaveTypeForm } from '../schemas/leave.schema';
import { leaveService as svc } from '../services/leave.service';
import type { LeaveType } from '../types';
import { LeaveMessages } from '@/features/leave/messages';

const fields = ['name', 'code', 'annualQuota', 'requiresHrApproval', 'allowNegativeBalance', 'isPaid', 'accrualMethod', 'carryForwardLimit', 'isEncashable', 'encashMaxDaysPerYear', 'encashMinBalance', 'description'] as const;
const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };

export function LeaveTypeModal({ open, onOpenChange, editing }: { open: boolean; onOpenChange: (v: boolean) => void; editing: LeaveType | null }) {
  const refresh = useRefreshLeave();
  const { data: company } = useActiveCompanyRecord();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<LeaveTypeForm>({ resolver: zodResolver(leaveTypeSchema) });
  const encashable = watch('isEncashable');

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? {
          name: editing.name, code: editing.code, annualQuota: editing.annualQuota, requiresHrApproval: editing.requiresHrApproval,
          allowNegativeBalance: editing.allowNegativeBalance, isPaid: editing.isPaid, accrualMethod: editing.accrualMethod, carryForwardLimit: editing.carryForwardLimit,
          isEncashable: editing.isEncashable, encashMaxDaysPerYear: editing.encashMaxDaysPerYear, encashMinBalance: editing.encashMinBalance, isActive: editing.isActive, description: editing.description ?? '',
        }
      : { name: '', code: '', annualQuota: 12, requiresHrApproval: false, allowNegativeBalance: false, isPaid: true, accrualMethod: 1, carryForwardLimit: 0, isEncashable: false, encashMaxDaysPerYear: 0, encashMinBalance: 0, isActive: true, description: '' });
  }, [open, editing, reset]);

  const onSubmit = async ({ isActive, ...v }: LeaveTypeForm) => {
    setFormError(null);
    try {
      const input = { ...v, code: v.code.toUpperCase(), description: v.description || null };
      if (editing) await svc.updateType(editing.id, { ...input, isActive });
      else if (company) await svc.createType(company.id, input);
      else throw new Error('The active company could not be loaded.');
      toast.success(editing ? LeaveMessages.LeaveTypeUpdated : LeaveMessages.LeaveTypeAdded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, fields);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={editing ? `Edit ${editing.name}` : 'Add leave type'}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="leave-type-form" loading={isSubmitting}>{editing ? 'Save' : 'Add leave type'}</Button></>}
    >
      <form id="leave-type-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-3">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-3">{formError}</p>}
        <Field label="Name" htmlFor="lt-name" error={errors.name?.message} className="sm:col-span-2"><Input id="lt-name" placeholder="Casual leave" aria-invalid={!!errors.name} {...register('name')} /></Field>
        <Field label="Code" htmlFor="lt-code" error={errors.code?.message}><Input id="lt-code" className="uppercase" placeholder="CL" aria-invalid={!!errors.code} {...register('code')} /></Field>
        <Field label="Days per year" htmlFor="lt-quota" error={errors.annualQuota?.message} hint="Every employee starts the year with this many. You can change it per person on the Balances tab.">
          <Input id="lt-quota" type="number" min={0} max={366} step={0.5} aria-invalid={!!errors.annualQuota} {...register('annualQuota', num)} />
        </Field>
        <Field label="Credited" htmlFor="lt-accrual" error={errors.accrualMethod?.message} className="sm:col-span-2" hint="Monthly credits a twelfth of the yearly days at the start of each month.">
          <Select id="lt-accrual" aria-invalid={!!errors.accrualMethod} {...register('accrualMethod', { valueAsNumber: true })}>
            <option value={1}>All at the start of the year</option>
            <option value={2}>Month by month</option>
          </Select>
        </Field>
        <Field label="Carry forward up to" htmlFor="lt-carry" error={errors.carryForwardLimit?.message} hint="Unused days moved into next year. 0 carries none.">
          <Input id="lt-carry" type="number" min={0} max={366} step={0.5} aria-invalid={!!errors.carryForwardLimit} {...register('carryForwardLimit', num)} />
        </Field>
        <div className="space-y-3 sm:col-span-2 sm:pt-6">
          <Checkbox id="lt-hr" label="HR approves after the manager" {...register('requiresHrApproval')} />
          <Checkbox id="lt-neg" label="Allow taking more than the balance" {...register('allowNegativeBalance')} />
          <Checkbox id="lt-paid" label="Paid leave (untick for loss of pay: payroll deducts the working days taken)" {...register('isPaid')} />
          <Checkbox id="lt-encash" label="Can be encashed (employees ask to be paid for unused days)" {...register('isEncashable')} />
          {editing && <Checkbox id="lt-active" label="In use (untick to stop new requests)" {...register('isActive')} />}
        </div>
        {encashable && (
          <>
            <Field label="Encash up to (per year)" htmlFor="lt-encmax" error={errors.encashMaxDaysPerYear?.message} hint="Days each employee may be paid for in a year.">
              <Input id="lt-encmax" type="number" min={0.5} max={365} step={0.5} aria-invalid={!!errors.encashMaxDaysPerYear} {...register('encashMaxDaysPerYear', num)} />
            </Field>
            <Field label="Days to keep" htmlFor="lt-encmin" error={errors.encashMinBalance?.message} hint="The balance left after encashing must be at least this." className="sm:col-span-2">
              <Input id="lt-encmin" type="number" min={0} max={366} step={0.5} className="sm:w-40" aria-invalid={!!errors.encashMinBalance} {...register('encashMinBalance', num)} />
            </Field>
          </>
        )}
        <Field label="Description" htmlFor="lt-desc" error={errors.description?.message} className="sm:col-span-3"><Textarea id="lt-desc" rows={2} {...register('description')} /></Field>
      </form>
    </Modal>
  );
}
