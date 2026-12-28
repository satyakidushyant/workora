'use client';

import * as Menu from '@radix-ui/react-dropdown-menu';
import { ArrowLeft, ChevronDown, KeyRound, Pencil, Plus, Workflow } from 'lucide-react';
import Link from 'next/link';
import { use, useMemo, useState, type ReactNode } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasModule } from '@workora/shared/hooks/useModule';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import {
  BankDetailDialog, EditEmployeeDialog, EmergencyContactDialog, PlacementDialog, PromoteDialog, TerminateDialog,
} from '@/features/employees/components/employee-dialogs';
import { RecordHistory } from '@/features/audit/components/record-history';
import { EmployeeDocumentsCard } from '@/features/documents/components/employee-documents-card';
import { EmployeeStatusBadge } from '@/features/employees/components/employee-status';
import { StatutoryIdsCard } from '@/features/compliance/components/statutory-ids-card';
import { SalaryCard } from '@/features/payroll/components/salary-card';
import { EmployeeAssetsCard } from '@/features/assets/components/employee-assets-card';
import { EmployeeOnboardingCard } from '@/features/onboarding/components/employee-onboarding-card';
import { EmployeeTrainingCard } from '@/features/training/components/employee-training-card';
import { EmployeeRecordsCard } from '@/features/company-moves/components/employee-records-card';
import { OrgChartMessages } from '@/features/org-chart/messages';
import { CreateUserModal } from '@/features/users/components/create-user-modal';
import { MoveCompanyDialog } from '@/features/company-moves/components/move-company-dialog';
import { useDirectReports, useEmployee, useLookup } from '@/features/employees/hooks/useEmployees';
import { historyChanges } from '@/features/employees/history';
import { EmploymentType, Gender, MaritalStatus, type BankDetail, type EmergencyContact } from '@/features/employees/types';

type Dialog = 'edit' | 'transfer' | 'move' | 'rehire' | 'promote' | 'terminate' | 'contact' | 'bank' | 'login' | null;

const maskAccount = (n: string) => (n.length > 4 ? `•••• ${n.slice(-4)}` : n);

function EmptyLine({ children }: { children: ReactNode }) {
  return <p className="text-sm text-slate-500">{children}</p>;
}

export default function EmployeeDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id: employeeId } = use(params);
  const { data: e, error, isLoading, mutate } = useEmployee(employeeId);
  const { data: reports } = useDirectReports(employeeId);
  const { data: departments } = useLookup('departments');
  const { data: designations } = useLookup('designations');
  const { data: branches } = useLookup('branches');
  const canUpdate = useHasPermission(Permissions.EmployeesUpdate);
  const canTransfer = useHasPermission(Permissions.EmployeesTransfer);
  const canTerminate = useHasPermission(Permissions.EmployeesTerminate);
  const canCreateLogin = useHasPermission(Permissions.UsersCreate);
  const canViewLogins = useHasPermission(Permissions.UsersView);
  const hasLifecycle = useHasModule(ModuleCodes.Lifecycle);
  const hasPayroll = useHasModule(ModuleCodes.Payroll);
  const canViewPay = useHasPermission(Permissions.PayrollView);
  const showSalary = hasPayroll && canViewPay;
  const hasCompliance = useHasModule(ModuleCodes.Compliance);
  const hasAssets = useHasModule(ModuleCodes.Assets);
  const canViewAssets = useHasPermission(Permissions.AssetsView);
  const showAssets = hasAssets && canViewAssets;
  const hasOnboarding = useHasModule(ModuleCodes.Onboarding);
  const canViewOnboarding = useHasPermission(Permissions.OnboardingView);
  const hasPerformance = useHasModule(ModuleCodes.Performance);
  const canManageTraining = useHasPermission(Permissions.TrainingManage);
  const hasDocuments = useHasModule(ModuleCodes.Documents);
  const canManageDocuments = useHasPermission(Permissions.DocumentsManage);
  const [dialog, setDialog] = useState<Dialog>(null);
  const [contact, setContact] = useState<EmergencyContact | null>(null);
  const [bank, setBank] = useState<BankDetail | null>(null);
  const loginFor = useMemo(() => (e ? { id: e.id, firstName: e.firstName, lastName: e.lastName, email: e.email, fullName: e.fullName } : undefined), [e]);

  if (!isUuid(employeeId)) return <LinkOutOfDate listHref="/app/employees" listLabel="Employees" />;
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !e) return <div className="space-y-4"><Skeleton className="h-10 w-72" /><Skeleton className="h-56" /></div>;

  const left = e.employmentStatus === 4 || e.employmentStatus === 5;
  const close = (open: boolean) => { if (!open) setDialog(null); };
  // The API sends the newest first; changes on the same day keep that order.
  const history = [...e.employmentHistory].sort((a, b) => b.effectiveDate.localeCompare(a.effectiveDate));
  const menuItem = 'flex cursor-pointer items-center rounded-md px-2 py-2 text-sm text-slate-700 outline-none data-[highlighted]:bg-slate-100 dark:text-slate-200 dark:data-[highlighted]:bg-slate-800';
  const hasActions = !left ? canTransfer || canUpdate || canTerminate : canUpdate;

  return (
    <>
      <Link href="/app/employees" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Employees</Link>
      <PageHeader
        title={e.fullName}
        description={<span className="flex items-center gap-2">{e.employeeCode} · {e.designationTitle ?? '—'} <EmployeeStatusBadge status={e.employmentStatus} /></span>}
        actions={
          <>
            {!left && <Button variant="ghost" asChild><Link href={`/app/org-chart?focus=${e.id}`}><Workflow className="h-4 w-4" aria-hidden /> {OrgChartMessages.ShowInChart}</Link></Button>}
            {e.userId != null && canViewLogins && <Button variant="ghost" asChild><Link href={`/app/users/${e.userId}`}><KeyRound className="h-4 w-4" aria-hidden /> Open login</Link></Button>}
            {e.userId == null && !left && canCreateLogin && <Button variant="secondary" onClick={() => setDialog('login')}><KeyRound className="h-4 w-4" aria-hidden /> Create login</Button>}
            {canUpdate && !left && <Button variant="secondary" onClick={() => setDialog('edit')}><Pencil className="h-4 w-4" /> Edit</Button>}
            {hasActions && (
              <Menu.Root>
                <Menu.Trigger asChild><Button variant="secondary">Actions <ChevronDown className="h-4 w-4" /></Button></Menu.Trigger>
                <Menu.Portal>
                  <Menu.Content align="end" sideOffset={6} className="z-50 min-w-48 rounded-lg border border-slate-200 bg-white p-1 shadow-lg dark:border-slate-700 dark:bg-slate-900">
                    {!left && canTransfer && <Menu.Item className={menuItem} onSelect={() => setDialog('transfer')}>Transfer</Menu.Item>}
                    {!left && canTransfer && hasLifecycle && <Menu.Item className={menuItem} onSelect={() => setDialog('move')}>Move to another company</Menu.Item>}
                    {!left && canUpdate && <Menu.Item className={menuItem} onSelect={() => setDialog('promote')}>Promote</Menu.Item>}
                    {!left && canTerminate && <Menu.Item className={`${menuItem} text-red-600 dark:text-red-400`} onSelect={() => setDialog('terminate')}>End employment</Menu.Item>}
                    {left && canUpdate && <Menu.Item className={menuItem} onSelect={() => setDialog('rehire')}>Rehire</Menu.Item>}
                  </Menu.Content>
                </Menu.Portal>
              </Menu.Root>
            )}
          </>
        }
      />

      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader title="Employment" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Department', value: e.departmentName },
              { label: 'Designation', value: e.designationTitle },
              { label: 'Branch', value: e.branchName },
              { label: 'Reports to', value: e.managerId ? <Link className="text-brand-600 hover:underline" href={`/app/employees/${e.managerId}`}>{e.managerName}</Link> : '—' },
              { label: 'Type', value: EmploymentType[e.employmentType] },
              { label: 'Hire date', value: formatDate(e.hireDate) },
              ...(e.terminationDate ? [{ label: 'Last working day', value: formatDate(e.terminationDate) }, { label: 'Reason', value: e.terminationReason }] : []),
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

        <Card>
          <CardHeader title="Emergency contacts" actions={canUpdate && <Button size="sm" variant="secondary" onClick={() => { setContact(null); setDialog('contact'); }}><Plus className="h-4 w-4" /> Add</Button>} />
          <CardBody>
            {e.emergencyContacts.length === 0 ? <EmptyLine>No emergency contacts yet.</EmptyLine> : (
              <ul className="divide-y divide-slate-100 dark:divide-slate-800">
                {e.emergencyContacts.map((c) => (
                  <li key={c.id} className="flex items-center justify-between gap-3 py-2 first:pt-0 last:pb-0">
                    <div className="min-w-0 text-sm">
                      <p className="flex items-center gap-2 font-medium text-slate-900 dark:text-slate-100">{c.name} {c.isPrimary && <Badge tone="info">Primary</Badge>}</p>
                      <p className="text-slate-500">{c.relationship} · {c.phoneNumber}{c.alternativePhoneNumber ? ` · ${c.alternativePhoneNumber}` : ''}</p>
                    </div>
                    {canUpdate && <Button size="icon" variant="ghost" aria-label={`Edit ${c.name}`} onClick={() => { setContact(c); setDialog('contact'); }}><Pencil className="h-4 w-4" /></Button>}
                  </li>
                ))}
              </ul>
            )}
          </CardBody>
        </Card>
        <Card>
          <CardHeader title="Bank accounts" actions={canUpdate && <Button size="sm" variant="secondary" onClick={() => { setBank(null); setDialog('bank'); }}><Plus className="h-4 w-4" /> Add</Button>} />
          <CardBody>
            {e.bankDetails.length === 0 ? <EmptyLine>No bank account yet. Payroll needs one.</EmptyLine> : (
              <ul className="divide-y divide-slate-100 dark:divide-slate-800">
                {e.bankDetails.map((b) => (
                  <li key={b.id} className="flex items-center justify-between gap-3 py-2 first:pt-0 last:pb-0">
                    <div className="min-w-0 text-sm">
                      <p className="flex items-center gap-2 font-medium text-slate-900 dark:text-slate-100">{b.bankName} {b.isPrimary && <Badge tone="info">Primary</Badge>}</p>
                      <p className="text-slate-500">{b.accountHolderName} · <span className="tabular-nums">{maskAccount(b.accountNumber)}</span>{b.branchCode ? ` · ${b.branchCode}` : ''}</p>
                    </div>
                    {canUpdate && <Button size="icon" variant="ghost" aria-label={`Edit ${b.bankName} account`} onClick={() => { setBank(b); setDialog('bank'); }}><Pencil className="h-4 w-4" /></Button>}
                  </li>
                ))}
              </ul>
            )}
          </CardBody>
        </Card>

        <Card>
          <CardHeader title="Direct reports" description={reports ? `${reports.length} ${reports.length === 1 ? 'person' : 'people'}` : undefined} />
          <CardBody>
            {!reports ? <Skeleton className="h-10" /> : reports.length === 0 ? <EmptyLine>Nobody reports to {e.firstName}.</EmptyLine> : (
              <ul className="space-y-2 text-sm">
                {reports.map((r) => (
                  <li key={r.id} className="flex items-center justify-between gap-3">
                    <Link href={`/app/employees/${r.id}`} className="font-medium text-brand-600 hover:underline">{r.fullName}</Link>
                    <span className="truncate text-slate-500">{r.designationTitle ?? '—'}</span>
                  </li>
                ))}
              </ul>
            )}
          </CardBody>
        </Card>
        {showSalary && <SalaryCard employeeId={e.id} hireDate={e.hireDate} canChange={!left} />}
        {hasOnboarding && canViewOnboarding && <EmployeeOnboardingCard employeeId={e.id} firstName={e.firstName} fullName={e.fullName} />}
        {hasPerformance && canManageTraining && <EmployeeTrainingCard employeeId={e.id} firstName={e.firstName} />}
        {hasDocuments && canManageDocuments && <EmployeeDocumentsCard employeeId={e.id} firstName={e.firstName} />}
        {showAssets && <EmployeeAssetsCard employeeId={e.id} firstName={e.firstName} />}
        {hasLifecycle && <EmployeeRecordsCard employeeId={e.id} />}
        {(hasPayroll || hasCompliance) && <StatutoryIdsCard employeeId={e.id} pan={e.pan} uan={e.uan} esicNumber={e.esicNumber} canEdit={canUpdate} />}
        <Card>
          <CardHeader title="Employment history" />
          <CardBody>
            {history.length === 0 ? <EmptyLine>No changes since joining on {formatDate(e.hireDate)}.</EmptyLine> : (
              <ol className="space-y-4 border-l border-slate-200 pl-4 dark:border-slate-700">
                {history.map((h) => {
                  const changes = historyChanges(h, { departments, designations, branches });
                  return (
                    <li key={h.id} className="relative text-sm">
                      <span className="absolute -left-[21px] top-1.5 h-2.5 w-2.5 rounded-full bg-brand-500" aria-hidden />
                      <p className="font-medium text-slate-900 dark:text-slate-100">{h.eventType} <span className="font-normal text-slate-500">· {formatDate(h.effectiveDate)}</span></p>
                      {changes.map((c) => <p key={c} className="text-slate-600 dark:text-slate-300">{c}</p>)}
                      {h.notes && <p className="text-slate-500">{h.notes}</p>}
                    </li>
                  );
                })}
              </ol>
            )}
          </CardBody>
        </Card>
        <RecordHistory entityName="Employee" entityId={e.id} className="lg:col-span-2" />
      </div>

      <EditEmployeeDialog employee={e} open={dialog === 'edit'} onOpenChange={close} />
      <PlacementDialog employee={e} mode="transfer" open={dialog === 'transfer'} onOpenChange={close} />
      <PlacementDialog employee={e} mode="rehire" open={dialog === 'rehire'} onOpenChange={close} />
      {e.userId == null && !left && canCreateLogin && (
        <CreateUserModal open={dialog === 'login'} onOpenChange={close} employee={loginFor} />
      )}
      {hasLifecycle && canTransfer && <MoveCompanyDialog employeeId={e.id} name={e.fullName} open={dialog === 'move'} onOpenChange={close} />}
      <PromoteDialog employee={e} open={dialog === 'promote'} onOpenChange={close} />
      <TerminateDialog employee={e} open={dialog === 'terminate'} onOpenChange={close} />
      <EmergencyContactDialog employee={e} editing={contact} open={dialog === 'contact'} onOpenChange={close} />
      <BankDetailDialog employee={e} editing={bank} open={dialog === 'bank'} onOpenChange={close} />
    </>
  );
}
