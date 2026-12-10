'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { CoreModuleCodes, OptionalModuleCodes, moduleLabel } from '@workora/shared/constants/modules';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { PlanLimits as L, PlanMessages as M } from '../messages';
import { planSchema, type PlanForm } from '../schemas/plan.schema';
import { platformService as svc } from '../services/platform.service';
import type { Plan } from '../types';

const FIELDS = ['name', 'code', 'description', 'price', 'billingCycle', 'maxEmployees', 'maxCompanies', 'trialDays', 'isPublic', 'modules'] as const;

const blank: PlanForm = {
  name: '', code: '', description: '', price: 0, billingCycle: 1, maxEmployees: 25, maxCompanies: 1, trialDays: 14, isPublic: true, modules: [],
};

const fromPlan = (p: Plan): PlanForm => ({
  name: p.name, code: p.code, description: p.description ?? '', price: p.price, billingCycle: p.billingCycle,
  maxEmployees: p.maxEmployees ?? 1, maxCompanies: p.maxCompanies ?? 1, trialDays: p.trialDays, isPublic: p.isPublic,
  modules: p.modules.filter((m) => !CoreModuleCodes.includes(m as never)),
});

/** Creates a plan (plan = null) or changes one. */
export function PlanModal({ open, plan, onClose, onDone }: { open: boolean; plan: Plan | null; onClose: () => void; onDone: () => void }) {
  const { register, control, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<PlanForm>({
    resolver: zodResolver(planSchema), defaultValues: blank,
  });
  useEffect(() => { if (open) reset(plan ? fromPlan(plan) : blank); }, [open, plan, reset]);

  const onSubmit = async (form: PlanForm) => {
    const input = {
      name: form.name, description: form.description, price: form.price, billingCycle: form.billingCycle,
      maxEmployees: form.maxEmployees, maxCompanies: form.maxCompanies, trialDays: form.trialDays, isPublic: form.isPublic, modules: form.modules,
    };
    try {
      const { message } = plan
        ? await svc.updatePlan(plan.uuid, { ...input, isActive: plan.isActive })
        : await svc.createPlan({ ...input, code: form.code || undefined });
      toast.success(message || M.Done);
      onClose();
      onDone();
    } catch (e) {
      const rest = applyServerErrors(e, setError, FIELDS);
      if (rest) toast.error(rest);
    }
  };

  const num = { valueAsNumber: true } as const;
  return (
    <Modal open={open} onOpenChange={(v) => { if (!v) onClose(); }} wide title={plan ? M.EditPlanTitle(plan.name) : M.NewPlanTitle} description={M.PlanText}
      footer={<><Button variant="secondary" onClick={onClose}>{M.Cancel}</Button>
        <Button type="submit" form="plan-form" loading={isSubmitting}>{plan ? M.Save : M.Create}</Button></>}>
      <form id="plan-form" className="grid gap-4 sm:grid-cols-2" onSubmit={handleSubmit(onSubmit)} noValidate>
        <Field label={M.Name} htmlFor="pl-name" error={errors.name?.message}>
          <Input id="pl-name" maxLength={L.NameMax} aria-invalid={!!errors.name} {...register('name')} />
        </Field>
        <Field label={M.Code} htmlFor="pl-code" error={errors.code?.message} hint={plan ? undefined : M.CodeHint}>
          <Input id="pl-code" maxLength={L.CodeMax} disabled={!!plan} aria-invalid={!!errors.code} {...register('code')} />
        </Field>
        <Field label={M.PlanDescription} htmlFor="pl-desc" error={errors.description?.message} className="sm:col-span-2">
          <Textarea id="pl-desc" rows={2} maxLength={L.DescriptionMax} aria-invalid={!!errors.description} {...register('description')} />
        </Field>
        <Field label={M.Price} htmlFor="pl-price" error={errors.price?.message}>
          <Input id="pl-price" type="number" min={0} step="0.01" aria-invalid={!!errors.price} {...register('price', num)} />
        </Field>
        <Field label={M.BillingCycle} htmlFor="pl-cycle" error={errors.billingCycle?.message}>
          <Select id="pl-cycle" {...register('billingCycle', { setValueAs: (v) => Number(v) })}>
            <option value={1}>{M.Month}</option><option value={2}>{M.Year}</option>
          </Select>
        </Field>
        <Field label={M.MaxEmployees} htmlFor="pl-emp" error={errors.maxEmployees?.message}>
          <Input id="pl-emp" type="number" min={1} step={1} aria-invalid={!!errors.maxEmployees} {...register('maxEmployees', num)} />
        </Field>
        <Field label={M.MaxCompanies} htmlFor="pl-comp" error={errors.maxCompanies?.message}>
          <Input id="pl-comp" type="number" min={1} step={1} aria-invalid={!!errors.maxCompanies} {...register('maxCompanies', num)} />
        </Field>
        <Field label={M.TrialDays} htmlFor="pl-trial" error={errors.trialDays?.message}>
          <Input id="pl-trial" type="number" min={0} step={1} aria-invalid={!!errors.trialDays} {...register('trialDays', num)} />
        </Field>
        <div className="flex items-end pb-2">
          <Checkbox id="pl-public" label={M.IsPublic} hint={M.IsPublicHint} {...register('isPublic')} />
        </div>

        <div className="sm:col-span-2">
          <p className="text-sm font-medium text-slate-800 dark:text-slate-200">{M.CoreModules}</p>
          <p className="mb-2 text-xs text-slate-500">{M.CoreModulesHint}</p>
          <div className="flex flex-wrap gap-1">{CoreModuleCodes.map((c) => <Badge key={c}>{moduleLabel(c)}</Badge>)}</div>
        </div>
        <Controller control={control} name="modules" render={({ field }) => {
          const chosen = new Set(field.value);
          const toggle = (c: string) => field.onChange(chosen.has(c) ? field.value.filter((m) => m !== c) : [...field.value, c]);
          return (
            <fieldset className="sm:col-span-2">
              <div className="mb-2 flex items-center justify-between">
                <legend className="text-sm font-medium text-slate-800 dark:text-slate-200">{M.OptionalModules} ({chosen.size}/{OptionalModuleCodes.length})</legend>
                <span className="flex gap-1">
                  <Button size="sm" variant="ghost" type="button" onClick={() => field.onChange([...OptionalModuleCodes])}>{M.SelectAll}</Button>
                  <Button size="sm" variant="ghost" type="button" onClick={() => field.onChange([])}>{M.SelectNone}</Button>
                </span>
              </div>
              <div className="grid gap-2 sm:grid-cols-3">
                {OptionalModuleCodes.map((c) => (
                  <Checkbox key={c} id={`pl-mod-${c}`} label={moduleLabel(c)} checked={chosen.has(c)} onChange={() => toggle(c)} />
                ))}
              </div>
              {errors.modules?.message && <p className="mt-1 text-xs text-red-600">{errors.modules.message}</p>}
            </fieldset>
          );
        }} />
      </form>
    </Modal>
  );
}
