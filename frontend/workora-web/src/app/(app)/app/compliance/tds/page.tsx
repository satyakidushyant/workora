'use client';

import { useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { PageHeader } from '@workora/shared/components/ui/card';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { ComplianceTabs } from '@/features/compliance/components/compliance-tabs';
import { TdsStatementView } from '@/features/compliance/components/tds-statement-view';
import { financialYearLabel, financialYearOf, financialYearOptions } from '@/features/compliance/format';
import { useTdsStatement } from '@/features/compliance/hooks/useCompliance';
import { complianceService } from '@/features/compliance/services/compliance.service';
import { EmployeePicker } from '@/features/employees/components/employee-picker';
import { localToday } from '@/lib/dates';

function TdsStatements() {
  const current = financialYearOf(localToday());
  const [year, setYear] = useState(current);
  const [employeeId, setEmployeeId] = useState<number | null>(null);
  const { data, error, isLoading, mutate } = useTdsStatement(employeeId, year);
  const canExport = useHasPermission(Permissions.ComplianceExport);

  return (
    <>
      <PageHeader title="Compliance" description="An employee's salary and tax deducted for a financial year." />
      <ComplianceTabs />
      <div className="mb-4 flex flex-wrap items-end gap-3 print:hidden">
        <Field label="Employee" htmlFor="tds-emp">
          <div className="w-72"><EmployeePicker id="tds-emp" value={employeeId} onChange={setEmployeeId} includeLeft /></div>
        </Field>
        <Field label="Financial year" htmlFor="tds-year">
          <Select id="tds-year" className="w-36" value={year} onChange={(e) => setYear(Number(e.target.value))}>
            {financialYearOptions(current).map((y) => <option key={y} value={y}>{financialYearLabel(y)}</option>)}
          </Select>
        </Field>
      </div>
      {!employeeId ? <EmptyState title="Choose an employee" /> :
        error ? <ErrorState message={error.message} onRetry={() => mutate()} /> :
          isLoading || !data ? <Skeleton className="h-96" /> : <TdsStatementView statement={data} onForm16={canExport ? () => complianceService.form16(data.employeeId, year) : undefined} />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.ComplianceView}><TdsStatements /></RequirePermission>;
}
