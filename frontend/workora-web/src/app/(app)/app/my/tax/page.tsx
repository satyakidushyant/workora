'use client';

import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { DeclarationFormCard } from '@/features/compliance/components/declaration-form';
import { MyProofsCard } from '@/features/compliance/components/tax-proofs';
import { TdsStatementView } from '@/features/compliance/components/tds-statement-view';
import { financialYearLabel, financialYearOf, financialYearOptions } from '@/features/compliance/format';
import { useMyDeclaration, useTdsStatement } from '@/features/compliance/hooks/useCompliance';
import { complianceService } from '@/features/compliance/services/compliance.service';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { localToday } from '@/lib/dates';

function MyTax() {
  const current = financialYearOf(localToday());
  const [year, setYear] = useState(current);
  const declaration = useMyDeclaration(year);
  const statement = useTdsStatement('mine', year);

  return (
    <>
      <PageHeader title="My tax" description="Declare your tax-saving investments and see the tax deducted from your salary." />
      <div className="mb-4 print:hidden">
        <Field label="Financial year" htmlFor="mt-year">
          <Select id="mt-year" className="w-36" value={year} onChange={(e) => setYear(Number(e.target.value))}>
            {financialYearOptions(current).map((y) => <option key={y} value={y}>{financialYearLabel(y)}</option>)}
          </Select>
        </Field>
      </div>
      <div className="space-y-6">
        <div className="print:hidden">
          {declaration.error ? <ErrorState message={declaration.error.message} onRetry={() => declaration.mutate()} /> :
            !declaration.data ? <Skeleton className="h-64" /> : (
              <div className="space-y-6">
                <DeclarationFormCard data={declaration.data} />
                <MyProofsCard data={declaration.data} />
              </div>
            )}
        </div>
        {statement.error ? <ErrorState message={statement.error.message} onRetry={() => statement.mutate()} /> :
          !statement.data ? <Skeleton className="h-96" /> : <TdsStatementView statement={statement.data} onForm16={() => complianceService.form16('mine', year)} />}
      </div>
    </>
  );
}

export default function Page() {
  const linked = useIsEmployee();
  return (
    <RequireModule module={ModuleCodes.Compliance}>
      <RequirePermission permission={Permissions.PayrollSelf}>
        {linked ? <MyTax /> : <><PageHeader title="My tax" /><NotLinked /></>}
      </RequirePermission>
    </RequireModule>
  );
}
