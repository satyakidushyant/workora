'use client';

import { Pencil, Plus } from 'lucide-react';
import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Permissions } from '@workora/shared/constants/permissions';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { PayrollTabs } from '@/features/payroll/components/payroll-tabs';
import { StructureModal } from '@/features/payroll/components/structure-modal';
import { componentValueText, wageText } from '@/features/payroll/format';
import { useSalaryStructures } from '@/features/payroll/hooks/usePayroll';
import type { SalaryStructure } from '@/features/payroll/types';

function StructuresPage() {
  const { data, error, isLoading, mutate } = useSalaryStructures();
  const [editing, setEditing] = useState<SalaryStructure | null>(null);
  const [open, setOpen] = useState(false);
  const edit = (s: SalaryStructure | null) => { setEditing(s); setOpen(true); };

  return (
    <>
      <PageHeader
        title="Payroll"
        description="Salary structures list what is added to and taken from each employee's basic."
        actions={<Button onClick={() => edit(null)}><Plus className="h-4 w-4" /> Add structure</Button>}
      />
      <PayrollTabs />
      <CompanyNote />
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : isLoading || !data ? <Skeleton className="h-40" /> : data.length === 0 ? (
        <Card><EmptyState title="No salary structures yet" description="Add one, then set each employee's salary on their profile." /></Card>
      ) : (
        <div className="grid gap-6 lg:grid-cols-2">
          {data.map((s) => (
            <Card key={s.id}>
              <CardHeader
                title={s.name}
                description={s.description ?? undefined}
                actions={<Button size="sm" variant="secondary" onClick={() => edit(s)}><Pencil className="h-4 w-4" /> Edit</Button>}
              />
              <CardBody>
                <ul className="divide-y divide-slate-100 text-sm dark:divide-slate-800">
                  <li className="flex justify-between gap-3 py-1.5 text-slate-500"><span>Basic</span><span>Set per employee</span></li>
                  {s.components.map((c) => (
                    <li key={c.id} className="flex items-center justify-between gap-3 py-1.5">
                      <span className="flex items-center gap-2">
                        {c.name} <span className="text-xs text-slate-400">{c.code}</span>
                        <Badge tone={c.type === 1 ? 'success' : 'warning'}>{c.type === 1 ? 'Earning' : 'Deduction'}</Badge>
                        {wageText(c) && <span className="text-xs text-slate-400">{wageText(c)}</span>}
                      </span>
                      <span className={c.calculationType === 4 ? 'break-all text-right font-mono text-xs text-slate-600 dark:text-slate-300' : 'tabular-nums text-slate-600 dark:text-slate-300'}>{componentValueText(c)}</span>
                    </li>
                  ))}
                </ul>
              </CardBody>
            </Card>
          ))}
        </div>
      )}
      <StructureModal open={open} onOpenChange={setOpen} editing={editing} />
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.PayrollManage}><StructuresPage /></RequirePermission>;
}
