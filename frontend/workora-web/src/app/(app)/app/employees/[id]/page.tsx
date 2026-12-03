'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { use } from 'react';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { EmployeeStatusBadge } from '@/features/employees/components/employee-status';
import { useEmployee } from '@/features/employees/hooks/useEmployees';
import { EmploymentType, Gender, MaritalStatus } from '@/features/employees/types';
import { formatDate } from '@workora/shared/lib/utils';

export default function EmployeeDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const { data: e, error, isLoading, mutate } = useEmployee(Number(id));

  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !e) return <div className="space-y-4"><Skeleton className="h-10 w-72" /><Skeleton className="h-56" /></div>;

  return (
    <>
      <Link href="/app/employees" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Employees</Link>
      <PageHeader title={e.fullName} description={<span className="flex items-center gap-2">{e.employeeCode} <EmployeeStatusBadge status={e.employmentStatus} /></span>} />
      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader title="Employment" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Department', value: e.departmentName },
              { label: 'Designation', value: e.designationTitle },
              { label: 'Branch', value: e.branchName },
              { label: 'Manager', value: e.managerName },
              { label: 'Type', value: EmploymentType[e.employmentType] },
              { label: 'Hire date', value: formatDate(e.hireDate) },
              ...(e.terminationDate ? [{ label: 'Left on', value: formatDate(e.terminationDate) }] : []),
            ]} />
          </CardBody>
        </Card>
        <Card>
          <CardHeader title="Personal" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Email', value: e.email },
              { label: 'Phone', value: e.phone },
              { label: 'Date of birth', value: formatDate(e.dateOfBirth) },
              { label: 'Gender', value: Gender[e.gender] },
              { label: 'Marital status', value: MaritalStatus[e.maritalStatus] },
              { label: 'Address', value: e.address },
            ]} />
          </CardBody>
        </Card>
      </div>
    </>
  );
}
