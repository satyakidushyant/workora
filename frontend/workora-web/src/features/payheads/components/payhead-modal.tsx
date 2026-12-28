'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useRefreshPayroll } from '@/features/payroll/hooks/usePayroll';
import { PayrollMessages } from '@/features/payroll/messages';
import { CalculationType, ComponentType, type CalculationTypeCode, type ComponentTypeCode } from '@/features/payroll/types';
import { PayheadMessages as Msg } from '../messages';
import { payheadSchema, type PayheadForm } from '../schemas/payhead.schema';
import { payheadsService as svc } from '../services/payheads.service';
import { PayheadCategory, type Payhead, type PayheadCategoryCode } from '../types';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };

/** Add a payhead, or change one. Pass null to close, 'new' to add. */
export function PayheadModal({ target, onOpenChange }: { target: Payhead | 'new' | null; onOpenChange: (v: boolean) => void }) {
  const refresh = useRefreshPayroll();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } = useForm<PayheadForm>({ resolver: zodResolver(payheadSchema) });
  const isFormula = Number(watch('calculationType')) === 4;
  const isEarning = Number(watch('type')) === 1;
  useEffect(() => {
    if (!target) return;
    setFormError(null);
    reset(target === 'new'
      ? { code: '', name: '', type: 1, category: 1, calculationType: 1, defaultValue: 0, isTaxable: true, formula: '', isPfWage: false, isEsiWage: true }
      : { code: target.code, name: target.name, type: target.type, category: target.category, calculationType: target.calculationType, defaultValue: target.defaultValue, isTaxable: target.isTaxable, formula: target.formula ?? '', isPfWage: target.isPfWage, isEsiWage: target.isEsiWage });
  }, [target, reset]);
  if (!target) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const editing = target === 'new' ? null : target;
  const codeLocked = !!editing && !editing.canChangeCode;

  const onSubmit = async (v: PayheadForm) => {
    setFormError(null);
    const body = {
      code: v.code.trim().toUpperCase(), name: v.name, type: v.type as ComponentTypeCode, category: v.category as PayheadCategoryCode,
      calculationType: v.calculationType as CalculationTypeCode, defaultValue: v.calculationType === 4 ? 0 : v.defaultValue, isTaxable: v.isTaxable,
      formula: v.calculationType === 4 ? v.formula ?? '' : null,
      isPfWage: v.type === 1 && v.isPfWage, isEsiWage: v.type === 1 && v.isEsiWage,
    };
    try {
      if (editing) await svc.update(editing.id, body);
      else await svc.create(body);
      toast.success(editing ? Msg.Saved : Msg.Added);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, ['code', 'name', 'type', 'category', 'calculationType', 'defaultValue', 'formula', 'isPfWage', 'isEsiWage']);
      setFormError(unmatched ? ApiError.from(e).message : null);
    }
  };

  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={editing ? Msg.EditTitle(editing.name) : Msg.AddTitle}
      description={editing ? Msg.EditNote : undefined}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>{Msg.Cancel}</Button><Button type="submit" form="payhead-form" loading={isSubmitting}>{Msg.Save}</Button></>}
    >
      <form id="payhead-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <div className="grid gap-4 sm:grid-cols-[1fr_10rem]">
          <Field label={Msg.Name} htmlFor="ph-name" error={errors.name?.message}>
            <Input id="ph-name" maxLength={100} placeholder="House rent allowance" aria-invalid={!!errors.name} {...register('name')} />
          </Field>
          <Field label={Msg.Code} htmlFor="ph-code" error={errors.code?.message} hint={codeLocked ? Msg.CodeLocked : Msg.CodeHint}>
            <Input id="ph-code" maxLength={20} className="uppercase" placeholder="HRA" readOnly={codeLocked} aria-invalid={!!errors.code} {...register('code')} />
          </Field>
        </div>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label={Msg.Kind} htmlFor="ph-type" error={errors.type?.message}>
            <Select id="ph-type" {...register('type', { valueAsNumber: true })}>
              {Object.entries(ComponentType).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label={Msg.Category} htmlFor="ph-category" error={errors.category?.message}>
            <Select id="ph-category" {...register('category', { valueAsNumber: true })}>
              {Object.entries(PayheadCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label={Msg.WorkedOutAs} htmlFor="ph-calc" error={errors.calculationType?.message}>
            <Select id="ph-calc" {...register('calculationType', { valueAsNumber: true })}>
              {Object.entries(CalculationType).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          {!isFormula && (
            <Field label={Msg.Value} htmlFor="ph-value" error={errors.defaultValue?.message}>
              <Input id="ph-value" type="number" min={0} step="0.01" aria-invalid={!!errors.defaultValue} {...register('defaultValue', num)} />
            </Field>
          )}
        </div>
        {isFormula && (
          <Field label={Msg.Formula} htmlFor="ph-formula" error={errors.formula?.message} hint={Msg.FormulaHelp}>
            <Input id="ph-formula" className="font-mono" maxLength={300} placeholder={PayrollMessages.FormulaPlaceholder} aria-invalid={!!errors.formula} {...register('formula')} />
          </Field>
        )}
        <label className="flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300">
          <input type="checkbox" className="h-4 w-4 rounded border-slate-300" {...register('isTaxable')} />
          {Msg.Taxable}
        </label>
        {isEarning && <p className="text-xs text-slate-500">{Msg.TaxableHint}</p>}
        {isEarning && (
          <div className="space-y-1">
            <div className="flex flex-wrap gap-x-6 gap-y-2">
              <label className="flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300">
                <input type="checkbox" className="h-4 w-4 rounded border-slate-300" {...register('isPfWage')} />
                {Msg.PfWage}
              </label>
              <label className="flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300">
                <input type="checkbox" className="h-4 w-4 rounded border-slate-300" {...register('isEsiWage')} />
                {Msg.EsiWage}
              </label>
            </div>
            {(errors.isPfWage || errors.isEsiWage) && <p role="alert" className="text-xs text-red-600">{(errors.isPfWage ?? errors.isEsiWage)?.message}</p>}
            <p className="text-xs text-slate-500">{Msg.WagesHint}</p>
          </div>
        )}
        <p className="text-xs text-slate-500">{Msg.StatutoryNote}</p>
      </form>
    </Modal>
  );
}
