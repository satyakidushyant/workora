'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Plus, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useFieldArray, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { toast } from '@workora/shared/store/toast.store';
import { useActiveCompanyRecord } from '@/features/company-setup/hooks/useCompanySetup';
import { addable } from '@/features/payheads/format';
import { usePayheads } from '@/features/payheads/hooks/usePayheads';
import { PayheadMessages } from '@/features/payheads/messages';
import { componentErrorPath, estimatePay, formatMoney, hasFormula } from '../format';
import { useRefreshPayroll, useStructurePreview } from '../hooks/usePayroll';
import { structureSchema, type StructureForm } from '../schemas/payroll.schema';
import { payrollService as svc } from '../services/payroll.service';
import { CalculationType, ComponentType, type SalaryComponentInput, type SalaryStructure } from '../types';
import { PayrollMessages } from '@/features/payroll/messages';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
const EXAMPLE_BASIC = 30000;
const blank = { name: '', code: '', type: 1 as const, calculationType: 1 as const, defaultValue: 0, isTaxable: true, formula: '', isPfWage: false, isEsiWage: true };

/** The lines as the API takes them: codes in capitals, a formula only on formula lines. */
const toInput = (c: StructureForm['components'][number]): SalaryComponentInput => ({
  name: c.name, code: (c.code ?? '').trim().toUpperCase(), type: Number(c.type) as 1 | 2, calculationType: Number(c.calculationType) as 1 | 2 | 3 | 4,
  defaultValue: Number.isFinite(c.defaultValue) ? c.defaultValue : 0, isTaxable: !!c.isTaxable,
  formula: Number(c.calculationType) === 4 ? (c.formula ?? '').trim() : null,
  isPfWage: Number(c.type) === 1 && !!c.isPfWage,
  isEsiWage: Number(c.type) === 1 && !!c.isEsiWage,
});

/** Add or edit a salary structure: the earnings and deductions paid on top of each employee's basic. */
export function StructureModal({ open, onOpenChange, editing }: { open: boolean; onOpenChange: (v: boolean) => void; editing: SalaryStructure | null }) {
  const refresh = useRefreshPayroll();
  const { data: company } = useActiveCompanyRecord();
  const { data: payheads } = usePayheads(open);
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, setError, watch, formState: { errors, isSubmitting } } =
    useForm<StructureForm>({ resolver: zodResolver(structureSchema) });
  const { fields, append, remove } = useFieldArray({ control, name: 'components' });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? {
          name: editing.name, description: editing.description ?? '',
          components: editing.components.map((c) => ({
            name: c.name, code: c.code, type: c.type, calculationType: c.calculationType, defaultValue: c.defaultValue, isTaxable: c.isTaxable,
            formula: c.formula ?? '', isPfWage: c.isPfWage, isEsiWage: c.isEsiWage,
          })),
        }
      : {
          name: '', description: '',
          components: [
            { name: 'House rent allowance', code: 'HRA', type: 1, calculationType: 2, defaultValue: 40, isTaxable: true, isPfWage: false, isEsiWage: true },
            { name: 'Provident fund', code: 'PF', type: 2, calculationType: 2, defaultValue: 12, isTaxable: false, isPfWage: false, isEsiWage: false },
          ],
        });
  }, [open, editing, reset]);

  const components = watch('components') ?? [];
  const offered = addable(payheads?.items ?? [], components.map((c) => c.code ?? ''));
  const lines = components.map(toInput);
  const withFormula = hasFormula(lines);
  const asked = useDebounce(open && withFormula ? lines : null, 500);
  const preview = useStructurePreview(EXAMPLE_BASIC, asked);
  const example = withFormula ? (preview.error ? null : preview.data ?? null) : estimatePay(EXAMPLE_BASIC, lines);
  const wages = withFormula && !preview.error ? preview.data ?? null : null;

  const onSubmit = async (v: StructureForm) => {
    setFormError(null);
    try {
      const input = {
        name: v.name, description: v.description || null,
        components: v.components.map(toInput),
        version: editing?.version,
      };
      if (editing) await svc.updateStructure(editing.id, input);
      else if (company) await svc.createStructure(company.id, input);
      else throw new Error('The active company could not be loaded.');
      toast.success(editing ? PayrollMessages.SalaryStructureSaved : PayrollMessages.SalaryStructureAdded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const lineErrors = ApiError.from(e).fieldErrors.filter((fe) => componentErrorPath(fe.field));
      lineErrors.forEach((fe) => setError(componentErrorPath(fe.field) as `components.${number}.formula`, { type: 'server', message: fe.message }));
      const unmatched = applyServerErrors(e, setError, ['name', 'description']);
      setFormError(unmatched && lineErrors.length === 0 ? ApiError.from(e).message : null);
    }
  };

  const cell = 'px-1 py-1.5 align-top';
  return (
    <Modal
      wide
      open={open}
      onOpenChange={onOpenChange}
      title={editing ? `Edit ${editing.name}` : 'Add salary structure'}
      description="Each employee gets a monthly basic. These lines are added to it (earnings) or taken from it (deductions)."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="structure-form" loading={isSubmitting}>{editing ? 'Save' : 'Add structure'}</Button></>}
    >
      <form id="structure-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        {editing && <p className="text-sm text-slate-500">Changes apply to payroll calculated from now on. Payslips already worked out keep their amounts.</p>}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Name" htmlFor="ss-name" error={errors.name?.message}><Input id="ss-name" placeholder="Staff" aria-invalid={!!errors.name} {...register('name')} /></Field>
          <Field label="Description" htmlFor="ss-desc" error={errors.description?.message}><Textarea id="ss-desc" rows={1} {...register('description')} /></Field>
        </div>

        <p className="text-xs text-slate-500">Give statutory deductions the codes PF, ESI, PT and TDS. Compliance returns read those lines.</p>
        <div className="overflow-x-auto">
          <table className="w-full min-w-[760px] text-sm">
            <thead>
              <tr className="text-left text-xs font-medium text-slate-500">
                <th className="px-1 pb-1">Name</th><th className="w-28 px-1 pb-1">Code</th><th className="w-32 px-1 pb-1">Kind</th>
                <th className="w-36 px-1 pb-1">Worked out as</th><th className="w-56 px-1 pb-1">Value</th><th className="w-16 px-1 pb-1">Taxable</th><th className="w-12 px-1 pb-1" title="Counts towards PF wages">PF</th><th className="w-12 px-1 pb-1" title="Counts towards ESI wages">ESI</th><th className="w-10" />
              </tr>
            </thead>
            <tbody>
              <tr className="text-slate-500">
                <td className={cell} colSpan={9}><span className="px-2">Basic (BASIC) · the monthly amount set for each employee</span></td>
              </tr>
              {fields.map((f, i) => {
                const e = errors.components?.[i];
                return (
                  <tr key={f.id}>
                    <td className={cell}>
                      <Input aria-label={`Name of line ${i + 1}`} aria-invalid={!!e?.name} {...register(`components.${i}.name`)} />
                      {e?.name && <p className="mt-1 text-xs text-red-600">{e.name.message}</p>}
                    </td>
                    <td className={cell}>
                      <Input aria-label={`Code of line ${i + 1}`} className="uppercase" aria-invalid={!!e?.code} {...register(`components.${i}.code`)} />
                      {e?.code && <p className="mt-1 text-xs text-red-600">{e.code.message}</p>}
                    </td>
                    <td className={cell}>
                      <Select aria-label={`Kind of line ${i + 1}`} {...register(`components.${i}.type`, { valueAsNumber: true })}>
                        {Object.entries(ComponentType).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
                      </Select>
                    </td>
                    <td className={cell}>
                      <Select aria-label={`Calculation of line ${i + 1}`} {...register(`components.${i}.calculationType`, { valueAsNumber: true })}>
                        {Object.entries(CalculationType).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
                      </Select>
                    </td>
                    <td className={cell}>
                      {Number(components[i]?.calculationType) === 4 ? (
                        <>
                          <Input aria-label={`Formula of line ${i + 1}`} className="font-mono text-xs" maxLength={300} placeholder={PayrollMessages.FormulaPlaceholder}
                            title={components[i]?.formula ?? ''} aria-invalid={!!e?.formula} {...register(`components.${i}.formula`)} />
                          {e?.formula && <p className="mt-1 text-xs text-red-600">{e.formula.message}</p>}
                        </>
                      ) : (
                        <>
                          <Input aria-label={`Value of line ${i + 1}`} type="number" min={0} step="0.01" aria-invalid={!!e?.defaultValue} {...register(`components.${i}.defaultValue`, num)} />
                          {e?.defaultValue && <p className="mt-1 text-xs text-red-600">{e.defaultValue.message}</p>}
                        </>
                      )}
                    </td>
                    <td className={`${cell} text-center`}>
                      <input type="checkbox" aria-label={`Line ${i + 1} is taxable`} className="mt-2.5 h-4 w-4 rounded border-slate-300" {...register(`components.${i}.isTaxable`)} />
                    </td>
                    {Number(components[i]?.type) === 1 ? (
                      <>
                        <td className={`${cell} text-center`}>
                          <input type="checkbox" aria-label={`Line ${i + 1} counts towards PF wages`} className="mt-2.5 h-4 w-4 rounded border-slate-300" {...register(`components.${i}.isPfWage`)} />
                        </td>
                        <td className={`${cell} text-center`}>
                          <input type="checkbox" aria-label={`Line ${i + 1} counts towards ESI wages`} className="mt-2.5 h-4 w-4 rounded border-slate-300" {...register(`components.${i}.isEsiWage`)} />
                        </td>
                      </>
                    ) : (
                      <td className={`${cell} text-center text-slate-400`} colSpan={2}><span className="mt-2 inline-block">—</span></td>
                    )}
                    <td className={cell}>
                      <Button type="button" size="icon" variant="ghost" aria-label={`Remove line ${i + 1}`} onClick={() => remove(i)}><Trash2 className="h-4 w-4" /></Button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="flex flex-wrap items-center gap-2">
            <Button type="button" variant="secondary" size="sm" onClick={() => append({ ...blank })}><Plus className="h-4 w-4" /> Add line</Button>
            {offered.length > 0 && (
              <div className="w-56">
                <Select aria-label={PayheadMessages.PickPayhead} value="" onChange={(e) => {
                  const p = offered.find((x) => x.id === Number(e.target.value));
                  if (p) append({ name: p.name, code: p.code, type: p.type, calculationType: p.calculationType, defaultValue: p.defaultValue, isTaxable: p.isTaxable, formula: p.formula ?? '', isPfWage: p.isPfWage, isEsiWage: p.isEsiWage });
                }}>
                  <option value="">{PayheadMessages.PickPayhead}</option>
                  {offered.map((p) => <option key={p.id} value={p.id}>{p.name} ({p.code})</option>)}
                </Select>
              </div>
            )}
          </div>
          {example ? (
            <p className="text-sm text-slate-500">
              On a basic of {formatMoney(EXAMPLE_BASIC)}: gross {formatMoney(example.gross)}, deductions {formatMoney(example.deductions)},{' '}
              <span className="font-medium text-slate-700 dark:text-slate-200">net {formatMoney(example.net)}</span>
              {wages && <> · PF wages {formatMoney(wages.pfWages)}, ESI wages {formatMoney(wages.esiWages)}</>}
            </p>
          ) : (
            <p className="text-sm text-slate-500">{preview.error ? PayrollMessages.ExampleNeedsFix : PayrollMessages.ExampleWorking}</p>
          )}
        </div>
        <p className="text-xs text-slate-500">% of gross earnings use the basic plus the other earnings. Deductions use the full gross. Fixed amounts are prorated when someone joins or leaves mid-month, except fixed deductions.</p>
        <p className="text-xs text-slate-500">{PayrollMessages.WagesNote}</p>
        {withFormula && <p className="text-xs text-slate-500">{PayrollMessages.FormulaHelp}</p>}
      </form>
    </Modal>
  );
}
