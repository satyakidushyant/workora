'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Download, Plus } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import useSWR from 'swr';
import { z } from 'zod';
import { Can, RequirePermission } from '@/components/access/access';
import { Badge, statusTone } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@/components/ui/card';
import { DataTable, Pagination, type Column } from '@/components/ui/data-table';
import { ErrorState, Skeleton } from '@/components/ui/feedback';
import { Field, Input, Select } from '@/components/ui/input';
import { Modal } from '@/components/ui/modal';
import { Permissions } from '@/constants/permissions';
import { organizationService } from '@/features/organization/services/organization.service';
import type { SupportAccessLog } from '@/features/organization/types';
import { applyServerErrors } from '@/lib/form-errors';
import { keys } from '@/lib/swr-keys';
import { formatDate, formatNumber } from '@/lib/utils';
import { reloadMe } from '@/services/session';
import { useSessionStore } from '@/store/session.store';
import { toast } from '@/store/toast.store';

/** Support log details are JSON ({ Method, Path, Reason, WriteAllowed }); older rows may be plain text. */
function parseDetails(details: string | null): { request?: string; reason?: string; write?: boolean; text?: string } {
  if (!details) return {};
  try {
    const d = JSON.parse(details) as { Method?: string; Path?: string; Reason?: string; WriteAllowed?: boolean };
    return { request: [d.Method, d.Path].filter(Boolean).join(' ') || undefined, reason: d.Reason, write: d.WriteAllowed };
  } catch {
    return { text: details };
  }
}

const logColumns: Column<SupportAccessLog>[] = [
  { key: 'when', header: 'When', cell: (l) => formatDate(l.timestamp, 'dd MMM yyyy, HH:mm') },
  { key: 'who', header: 'Platform user', cell: (l) => l.actorEmail ?? '—' },
  { key: 'reason', header: 'Reason', cell: (l) => { const d = parseDetails(l.details); return d.reason ?? d.text ?? '—'; } },
  {
    key: 'request',
    header: 'Request',
    cell: (l) => {
      const d = parseDetails(l.details);
      return (
        <span className="flex items-center gap-2">
          <code className="text-xs">{d.request ?? l.action}</code>
          {d.write && <Badge tone="warning">Write access</Badge>}
        </span>
      );
    },
  },
];

function SupportLog({ tenantUuid }: { tenantUuid: string }) {
  const [page, setPage] = useState(1);
  const { data, error, isLoading, mutate } = useSWR(keys.supportLog(tenantUuid, page), () => organizationService.supportLog(page));
  return (
    <Card className="mt-6">
      <CardHeader title="Support access log" description="Every time Workora support opened your organization, and why." />
      <DataTable columns={logColumns} rows={data?.items} rowKey={(l) => `${l.timestamp}-${l.action}`} loading={isLoading} error={error?.message} onRetry={() => mutate()} />
      {data && <Pagination page={page} pageSize={10} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}

const companySchema = z.object({
  name: z.string().trim().min(2, 'Enter the company name').max(200),
  code: z.string().trim().min(2, 'At least 2 characters').max(20).regex(/^[A-Za-z0-9_-]+$/, 'Letters, digits, - and _ only'),
  currency: z.string().length(3),
});
type CompanyValues = z.infer<typeof companySchema>;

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
      toast.success('Company added', 'Switch to it from the company menu at the top.');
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
        <ul className="divide-y divide-slate-100 dark:divide-slate-800">
          {me?.companies.map((c) => (
            <li key={c.uuid} className="flex items-center justify-between px-5 py-3 text-sm">
              <span className="font-medium">{c.name} <span className="ml-1 text-xs text-slate-500">{c.code}</span></span>
              <span className="flex gap-1">
                {c.isDefault && <Badge>Default</Badge>}
                {c.uuid === me.activeCompany?.uuid && <Badge tone="info">Active</Badge>}
              </span>
            </li>
          ))}
        </ul>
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
