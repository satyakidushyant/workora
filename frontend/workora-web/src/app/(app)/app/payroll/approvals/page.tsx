'use client';

import { ArrowDown, ArrowUp, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, PageHeader } from '@workora/shared/components/ui/card';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { PayrollTabs } from '@/features/payroll/components/payroll-tabs';
import { useApprovalSetup } from '@/features/payroll-approvals/hooks/usePayrollApprovals';
import { levelsProblem, MAX_LEVELS, moveLevel, NAME_MAX } from '@/features/payroll-approvals/levels';
import { PayrollApprovalMessages as M } from '@/features/payroll-approvals/messages';
import { payrollApprovalService as svc } from '@/features/payroll-approvals/services/payroll-approval.service';
import type { ApprovalLevelInput } from '@/features/payroll-approvals/types';

const problemText = { 'too-many': M.Max(MAX_LEVELS), name: M.NameRequired, repeated: M.NamesRepeated, role: M.RoleRequired } as const;

function ApprovalLevelsPage() {
  const { data, error, mutate } = useApprovalSetup();
  const canEdit = useHasPermission(Permissions.SettingsManage);
  // The levels being edited; until the first change, the saved ones.
  const [edited, setLevels] = useState<ApprovalLevelInput[] | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const levels = edited ?? data?.levels.map((l) => ({ name: l.name, roleId: l.roleId })) ?? null;

  if (error && !data) return <ErrorState message={error.message} onRetry={() => mutate()} />;

  const change = (i: number, patch: Partial<ApprovalLevelInput>) => {
    setProblem(null);
    setLevels((levels ?? []).map((l, j) => (j === i ? { ...l, ...patch } : l)));
  };

  const save = async () => {
    if (!levels) return;
    const p = levelsProblem(levels);
    if (p) { setProblem(problemText[p]); return; }
    setSaving(true);
    try {
      const saved = await svc.save(levels.map((l) => ({ name: l.name.trim(), roleId: l.roleId })));
      await mutate(saved, { revalidate: false });
      setLevels(null);
      toast.success(M.Saved);
    } catch (e) {
      setProblem(ApiError.from(e).message);
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <PageHeader title={M.Title} description={M.Description} actions={canEdit && levels && <Button loading={saving} onClick={save}>{M.Save}</Button>} />
      <PayrollTabs />
      <CompanyNote />
      {!data || !levels ? <Skeleton className="h-48" /> : (
        <div className="space-y-4">
          {!canEdit && <Alert tone="info" title={M.ReadOnly} />}
          {data.roles.length === 0 && <Alert tone="warning" title={M.NoRoles} />}
          {problem && <p role="alert" className="text-sm text-red-600 dark:text-red-400">{problem}</p>}
          <Card>
            <CardBody className="space-y-3">
              {levels.length === 0 && <p className="text-sm text-slate-500">{M.None}</p>}
              {levels.map((l, i) => (
                <div key={i} className="flex flex-wrap items-end gap-3 rounded-lg border border-slate-200 p-3 dark:border-slate-800">
                  <span className="mb-2 w-16 text-sm font-medium text-slate-500">{M.Level(i + 1)}</span>
                  <Field label={M.Name} htmlFor={`al-name-${i}`}>
                    <Input id={`al-name-${i}`} className="w-56" maxLength={NAME_MAX} placeholder={M.NamePlaceholder} value={l.name} disabled={!canEdit}
                      onChange={(e) => change(i, { name: e.target.value })} />
                  </Field>
                  <Field label={M.Role} htmlFor={`al-role-${i}`}>
                    <Select id={`al-role-${i}`} className="w-56" value={l.roleId || ''} disabled={!canEdit} onChange={(e) => change(i, { roleId: Number(e.target.value) })}>
                      <option value="">{M.ChooseRole}</option>
                      {data.roles.map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}
                    </Select>
                  </Field>
                  {canEdit && (
                    <div className="mb-0.5 flex gap-1 sm:ml-auto">
                      <Button variant="ghost" aria-label={M.Up} title={M.Up} disabled={i === 0} onClick={() => setLevels(moveLevel(levels, i, -1))}><ArrowUp className="h-4 w-4" /></Button>
                      <Button variant="ghost" aria-label={M.Down} title={M.Down} disabled={i === levels.length - 1} onClick={() => setLevels(moveLevel(levels, i, 1))}><ArrowDown className="h-4 w-4" /></Button>
                      <Button variant="ghost" aria-label={M.Remove} title={M.Remove} onClick={() => { setProblem(null); setLevels(levels.filter((_, j) => j !== i)); }}><Trash2 className="h-4 w-4" /></Button>
                    </div>
                  )}
                </div>
              ))}
              {canEdit && (
                <Button variant="secondary" disabled={levels.length >= MAX_LEVELS} onClick={() => setLevels([...levels, { name: '', roleId: 0 }])}>
                  <Plus className="h-4 w-4" /> {M.Add}
                </Button>
              )}
              {levels.length >= MAX_LEVELS && <p className="text-xs text-slate-500">{M.Max(MAX_LEVELS)}</p>}
            </CardBody>
          </Card>
        </div>
      )}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PayrollView}><ApprovalLevelsPage /></RequirePermission>;
}
