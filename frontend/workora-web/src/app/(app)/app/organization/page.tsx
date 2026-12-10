'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Download, Plus } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import useSWR from 'swr';
import { Can, RequirePermission } from '@workora/shared/components/access/access';
import { Badge, statusTone } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination } from '@workora/shared/components/ui/data-table';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import type { Company } from '@/features/organization/types';
import { Permissions } from '@workora/shared/constants/permissions';
import { supportLogColumns } from '@workora/shared/components/support/support-log-columns';
import { companySchema, type CompanyValues } from '@/features/organization/schemas/company.schema';
import { organizationService } from '@/features/organization/services/organization.service';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { keys } from '@/lib/swr-keys';
import { formatDate, formatNumber } from '@workora/shared/lib/utils';
import { reloadMe } from '@workora/shared/services/session';
import { useSessionStore } from '@workora/shared/store/session.store';
import { toast } from '@workora/shared/store/toast.store';
import { OrganizationMessages } from '@/features/organization/messages';


function SupportLog({ tenantUuid }: { tenantUuid: string }) {
  const [page, setPage] = useState(1);
  const { data, error, isLoading, mutate } = useSWR(keys.supportLog(tenantUuid, page), () => organizationService.supportLog(page));
  return (
    <Card className="mt-6">
      <CardHeader title="Support access log" description="Every time Workora support opened your organization, and why." />
      <DataTable columns={supportLogColumns} rows={data?.items} rowKey={(l) => l.uuid} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      {data && <Pagination page={page} pageSize={10} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}

/** Every company of the organization; the owner deactivates one nobody works in any more, or reactivates it. */
function CompanyList({ tenantUuid }: { tenantUuid: string }) {
  const me = useSessionStore((s) => s.me);
  const { data, error, isLoading, mutate } = useSWR(keys.tenantCompanies(tenantUuid), organizationService.companies);
  const [target, setTarget] = useState<Company | null>(null);
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <div className="p-5"><Skeleton className="h-16" /></div>;

  const confirm = async () => {
    if (!target) return;
    try {
      const res = await organizationService.setCompanyActive(target.uuid, !target.isActive);
      toast.success(target.isActive ? OrganizationMessages.CompanyDeactivated : OrganizationMessages.CompanyReactivated, res.name);
      await Promise.all([mutate(), reloadMe()]);
    } catch (e) {
      toast.error(ApiError.from(e).message || OrganizationMessages.CouldNotChangeCompany);
      throw e;
    }
  };

  return (
    <>
      <ul className="divide-y divide-slate-100 dark:divide-slate-800">
        {data.map((c) => (
          <li key={c.uuid} className="flex items-center justify-between gap-3 px-5 py-3 text-sm">
            <span className={c.isActive ? 'font-medium' : 'font-medium text-slate-400'}>{c.name} <span className="ml-1 text-xs text-slate-500">{c.code}</span></span>
            <span className="flex items-center gap-2">
              {!c.isActive && <Badge tone="neutral">{OrganizationMessages.Deactivated}</Badge>}
              {me?.companies.find((m) => m.uuid === c.uuid)?.isDefault && <Badge>Default</Badge>}
              {c.uuid === me?.activeCompany?.uuid && <Badge tone="info">Active</Badge>}
              <Can permission={Permissions.CompanyCreate}>
                {c.uuid !== me?.activeCompany?.uuid && (
                  <Button size="sm" variant="secondary" onClick={() => setTarget(c)}>
                    {c.isActive ? OrganizationMessages.Deactivate : OrganizationMessages.Reactivate}
                  </Button>
                )}
              </Can>
            </span>
          </li>
        ))}
      </ul>
      <ConfirmModal
        open={target != null}
        onOpenChange={(o) => { if (!o) setTarget(null); }}
        title={target?.isActive ? OrganizationMessages.DeactivateTitle(target.name) : OrganizationMessages.ReactivateTitle(target?.name ?? '')}
        description={target?.isActive ? OrganizationMessages.DeactivateBody : OrganizationMessages.ReactivateBody}
        confirmLabel={target?.isActive ? OrganizationMessages.Deactivate : OrganizationMessages.Reactivate}
        danger={target?.isActive}
        onConfirm={confirm}
      />
    </>
  );
}

function AddCompanyModal({ open, onOpenChange }: { open: boolean; onOpenChange: (v: boolean) => void }) {
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, setError, reset, formState: { errors, isSubmitting } } = useForm<CompanyValues>({
    resolver: zodResolver(companySchema),
    defaultValues: { currency: 'INR' },
  });
  const onSubmit = async (v: CompanyValues) => {
    setFormError(null);
    try {
      await organizationService.createCompany({ ...v, code: v.code.toUpperCase(), fiscalYearStartMonth: 4 });
      await reloadMe();
      toast.success(OrganizationMessages.CompanyAdded, OrganizationMessages.SwitchToItFromCompany);
      reset();
      onOpenChange(false);
    } catch (e) {
      setFormError(applyServerErrors(e, setError, ['name', 'code', 'currency']));
    }
  };
  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Add a company"
      description="A separate legal entity in your organization, with its own employees and payroll."
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="company-form" loading={isSubmitting}>Add company</Button></>}
    >
      <form id="company-form" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <p role="alert" className="text-sm text-red-600">{formError}</p>}
        <Field label="Name" htmlFor="c-name" error={errors.name?.message}><Input id="c-name" {...register('name')} /></Field>
        <Field label="Code" htmlFor="c-code" error={errors.code?.message}><Input id="c-code" className="uppercase" {...register('code')} /></Field>
        <Field label="Currency" htmlFor="c-cur"><Select id="c-cur" {...register('currency')}><option>INR</option><option>USD</option><option>EUR</option><option>GBP</option><option>AED</option></Select></Field>
      </form>
    </Modal>
  );
}

function OrganizationContent() {
  const me = useSessionStore((s) => s.me);
  const tenantUuid = me?.tenant?.uuid ?? 'none';
  const { data: org, error, isLoading, mutate } = useSWR(keys.tenant(tenantUuid), organizationService.profile);
  const [addOpen, setAddOpen] = useState(false);
  const [exporting, setExporting] = useState(false);

  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !org) return <div className="space-y-4"><Skeleton className="h-10 w-72" /><Skeleton className="h-56" /></div>;

  const sub = org.subscription;
  const atCompanyLimit = sub.companyLimit != null && sub.companiesUsed >= sub.companyLimit;

  const onExport = async () => {
    setExporting(true);
    try {
      await organizationService.exportData();
    } catch {
      // The interceptor shows the error.
    } finally {
      setExporting(false);
    }
  };

  return (
    <>
      <PageHeader
        title={org.name}
        description={<span className="flex items-center gap-2">{org.code} <Badge tone={statusTone(org.status)}>{org.status}</Badge></span>}
        actions={<Can permission={Permissions.TenantManage}><Button variant="secondary" onClick={onExport} loading={exporting}><Download className="h-4 w-4" /> Export data</Button></Can>}
      />
      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader title="Organization" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Legal name', value: org.legalName },
              { label: 'Email', value: org.primaryEmail },
              { label: 'Phone', value: org.phone },
              { label: 'Time zone', value: org.timeZone },
            ]} />
          </CardBody>
        </Card>
        <Card>
          <CardHeader title="Subscription" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Plan', value: sub.planName },
              { label: 'Status', value: <Badge tone={statusTone(sub.status)}>{sub.status ?? '—'}</Badge> },
              { label: 'Renews / ends', value: formatDate(sub.endDate) },
              { label: 'Employees', value: `${formatNumber(sub.seatsUsed)} of ${sub.seatLimit ? formatNumber(sub.seatLimit) : 'unlimited'}` },
              { label: 'Companies', value: `${formatNumber(sub.companiesUsed)} of ${sub.companyLimit ? formatNumber(sub.companyLimit) : 'unlimited'}` },
              { label: 'Modules', value: `${sub.modules.length} included` },
            ]} />
          </CardBody>
        </Card>
      </div>

      <Card className="mt-6">
        <CardHeader
          title="Companies"
          description="Legal entities in this organization."
          actions={
            <Can permission={Permissions.CompanyCreate}>
              <Button size="sm" onClick={() => setAddOpen(true)} disabled={atCompanyLimit} title={atCompanyLimit ? 'Your plan allows no more companies' : undefined}>
                <Plus className="h-4 w-4" /> Add company
              </Button>
            </Can>
          }
        />
        <CompanyList tenantUuid={tenantUuid} />
      </Card>

      <Can permission={Permissions.TenantManage}><SupportLog tenantUuid={tenantUuid} /></Can>
      <AddCompanyModal open={addOpen} onOpenChange={setAddOpen} />
    </>
  );
}

export default function OrganizationPage() {
  return (
    <RequirePermission permission={Permissions.BillingView}>
      <OrganizationContent />
    </RequirePermission>
  );
}
