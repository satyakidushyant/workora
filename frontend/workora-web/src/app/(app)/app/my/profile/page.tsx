'use client';

import { KeyRound, Pencil } from 'lucide-react';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { formatDate } from '@workora/shared/lib/utils';
import { useSessionStore } from '@workora/shared/store/session.store';
import { EmployeeStatusBadge } from '@/features/employees/components/employee-status';
import { EmploymentType, Gender } from '@/features/employees/types';
import { NotLinked } from '@/features/my/components/not-linked';
import { ContactModal, PasswordModal } from '@/features/my/components/profile-modals';
import { useIsEmployee, useMyProfile } from '@/features/my/hooks/useMy';

const date = (v: string | null | undefined) => (v ? formatDate(v, 'dd MMM yyyy') : '—');

export default function MyProfilePage() {
  const linked = useIsEmployee();
  const email = useSessionStore((s) => s.me?.email ?? '');
  const { data: p, error, isLoading, mutate } = useMyProfile(linked);
  const [contactOpen, setContactOpen] = useState(false);
  const [passwordOpen, setPasswordOpen] = useState(false);

  return (
    <>
      <PageHeader
        title="My profile"
        description={p ? `${p.fullName} · ${p.employeeCode}` : 'Your work and contact details.'}
        actions={<Button variant="secondary" onClick={() => setPasswordOpen(true)}><KeyRound className="h-4 w-4" /> Change password</Button>}
      />
      {!linked ? (
        <div className="space-y-4">
          <NotLinked />
          <Card><CardHeader title="Account" /><div className="p-5"><DefinitionList items={[{ label: 'Sign-in email', value: email }]} /></div></Card>
        </div>
      ) : error ? (
        <Card><ErrorState message={error.message} onRetry={() => mutate()} /></Card>
      ) : isLoading || !p ? (
        <Skeleton className="h-64" />
      ) : (
        <div className="grid gap-6 lg:grid-cols-2">
          <Card>
            <CardHeader title="Work" />
            <div className="p-5">
              <DefinitionList
                items={[
                  { label: 'Employee code', value: p.employeeCode },
                  { label: 'Status', value: <EmployeeStatusBadge status={p.employmentStatus} /> },
                  { label: 'Department', value: p.departmentName ?? '—' },
                  { label: 'Designation', value: p.designationTitle ?? '—' },
                  { label: 'Branch', value: p.branchName ?? '—' },
                  { label: 'Manager', value: p.managerName ?? '—' },
                  { label: 'Joined', value: date(p.hireDate) },
                  { label: 'Type', value: EmploymentType[p.employmentType] },
                ]}
              />
            </div>
          </Card>
          <Card>
            <CardHeader
              title="Personal and contact"
              actions={<Button size="sm" variant="ghost" onClick={() => setContactOpen(true)}><Pencil className="h-4 w-4" /> Edit</Button>}
            />
            <div className="p-5">
              <DefinitionList
                items={[
                  { label: 'Work email', value: p.email },
                  { label: 'Phone', value: p.phone ?? '—' },
                  { label: 'Address', value: p.address ? <span className="whitespace-pre-line">{p.address}</span> : '—' },
                  { label: 'Date of birth', value: date(p.dateOfBirth) },
                  { label: 'Gender', value: Gender[p.gender] },
                ]}
              />
              <p className="mt-4 text-xs text-slate-500">You can change your phone and address. Ask HR for anything else.</p>
            </div>
          </Card>
        </div>
      )}
      <ContactModal open={contactOpen} onOpenChange={setContactOpen} profile={p} />
      <PasswordModal open={passwordOpen} onOpenChange={setPasswordOpen} />
    </>
  );
}
