'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Plus, Search } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { RowActions } from '@/features/company-setup/components/row-actions';
import { CompanyNote, SetupGuard } from '@/features/company-setup/components/setup-layout';
import { useActiveCompanyRecord, useBranches, useRefreshMasters } from '@/features/company-setup/hooks/useCompanySetup';
import { setupErrorMessage, CompanySetupMessages } from '@/features/company-setup/messages';
import { branchSchema, type BranchForm } from '@/features/company-setup/schemas/company-setup.schema';
import { companySetupService as svc } from '@/features/company-setup/services/company-setup.service';
import { hasProfessionalTax, INDIAN_STATES, stateLabel } from '@/features/company-setup/states';
import type { Branch } from '@/features/company-setup/types';
import { coord, currentPosition } from '@/features/field/geo';

const PAGE_SIZE = 20;
const fields = ['name', 'code', 'location', 'address', 'timezone', 'isHeadOffice', 'state', 'latitude', 'longitude', 'geofenceRadiusMeters'] as const;
const num = (v: string | undefined) => (v ? Number(v) : null);
const FALLBACK_ZONES = ['Asia/Kolkata', 'Asia/Dubai', 'Asia/Singapore', 'Europe/London', 'Europe/Berlin', 'America/New_York', 'America/Los_Angeles', 'Australia/Sydney', 'UTC'];

function useTimeZones() {
  return useMemo(() => {
    try {
      return (Intl as unknown as { supportedValuesOf?: (k: string) => string[] }).supportedValuesOf?.('timeZone') ?? FALLBACK_ZONES;
    } catch {
      return FALLBACK_ZONES;
    }
  }, []);
}

function BranchModal({ open, onOpenChange, editing }: { open: boolean; onOpenChange: (v: boolean) => void; editing: Branch | null }) {
  const refresh = useRefreshMasters();
  const { data: company } = useActiveCompanyRecord();
  const zones = useTimeZones();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, setValue, watch, formState: { errors, isSubmitting } } = useForm<BranchForm>({ resolver: zodResolver(branchSchema) });
  const [locating, setLocating] = useState(false);

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? { name: editing.name, code: editing.code, location: editing.location, address: editing.address ?? '', timezone: editing.timezone, isHeadOffice: editing.isHeadOffice, state: editing.state ?? '',
          latitude: editing.latitude?.toString() ?? '', longitude: editing.longitude?.toString() ?? '', geofenceRadiusMeters: editing.geofenceRadiusMeters?.toString() ?? '' }
      : { name: '', code: '', location: '', address: '', timezone: Intl.DateTimeFormat().resolvedOptions().timeZone || 'Asia/Kolkata', isHeadOffice: false, state: '',
          latitude: '', longitude: '', geofenceRadiusMeters: '' });
  }, [open, editing, reset]);

  const onSubmit = async (v: BranchForm) => {
    setFormError(null);
    try {
      const input = { ...v, code: v.code.toUpperCase(), address: v.address || null, state: v.state || null,
        latitude: num(v.latitude), longitude: num(v.longitude), geofenceRadiusMeters: num(v.geofenceRadiusMeters) };
      if (editing) await svc.updateBranch(editing.id, input);
      else if (company) await svc.createBranch(company.id, input);
      else throw new Error('The active company could not be loaded.');
      toast.success(editing ? CompanySetupMessages.BranchUpdated : CompanySetupMessages.BranchAdded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, fields);
      setFormError(unmatched ? setupErrorMessage(e) : null);
    }
  };

  const takePlace = async () => {
    setLocating(true);
    try {
      const p = await currentPosition();
      setValue('latitude', String(coord(p.latitude)), { shouldValidate: true });
      setValue('longitude', String(coord(p.longitude)), { shouldValidate: true });
      toast.success(CompanySetupMessages.PlaceTaken);
    } catch (e) {
      toast.error(CompanySetupMessages.PlaceFromHere, (e as Error).message);
    } finally {
      setLocating(false);
    }
  };

  // Keep the saved zone selectable even if this browser doesn't list it.
  const current = watch('timezone');
  const options = current && !zones.includes(current) ? [current, ...zones] : zones;

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={editing ? `Edit ${editing.name}` : 'Add branch'}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="branch-form" loading={isSubmitting}>{editing ? 'Save' : 'Add branch'}</Button></>}
    >
      <form id="branch-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-3">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-3">{formError}</p>}
        <Field label="Name" htmlFor="b-name" error={errors.name?.message} className="sm:col-span-2"><Input id="b-name" aria-invalid={!!errors.name} {...register('name')} /></Field>
        <Field label="Code" htmlFor="b-code" error={errors.code?.message}><Input id="b-code" className="uppercase" aria-invalid={!!errors.code} {...register('code')} /></Field>
        <Field label="City / location" htmlFor="b-loc" error={errors.location?.message}><Input id="b-loc" aria-invalid={!!errors.location} {...register('location')} /></Field>
        <Field label="Time zone" htmlFor="b-tz" error={errors.timezone?.message} className="sm:col-span-2">
          <Select id="b-tz" aria-invalid={!!errors.timezone} {...register('timezone')}>
            {options.map((z) => <option key={z} value={z}>{z.replace(/_/g, ' ')}</option>)}
          </Select>
        </Field>
        <Field
          label="State"
          htmlFor="b-state"
          error={errors.state?.message}
          hint={hasProfessionalTax(watch('state')) ? 'Payroll deducts this state\'s professional tax.' : 'Decides professional tax on payslips.'}
          className="sm:col-span-3"
        >
          <Select id="b-state" aria-invalid={!!errors.state} {...register('state')}>
            <option value="">Not in India / not set</option>
            {INDIAN_STATES.map((s) => <option key={s.code} value={s.code}>{s.name}</option>)}
          </Select>
        </Field>
        <Field label="Address" htmlFor="b-addr" error={errors.address?.message} className="sm:col-span-3"><Textarea id="b-addr" rows={2} {...register('address')} /></Field>
        <div className="sm:col-span-3"><Checkbox id="b-head" label="Head office" hint="The company's main office." {...register('isHeadOffice')} /></div>
        <fieldset className="grid gap-4 sm:col-span-3 sm:grid-cols-3">
          <legend className="mb-1 text-sm font-medium text-slate-900 dark:text-slate-100">Check-in place</legend>
          <p className="-mt-1 text-xs text-slate-500 sm:col-span-3">
            When the company records check-in locations, the register shows how far each web check-in was from here, and with a radius,
            check-ins further away are refused.{' '}
            <button type="button" className="font-medium text-brand-700 underline disabled:opacity-50 dark:text-brand-300" onClick={takePlace} disabled={locating}>
              {locating ? 'Finding you…' : CompanySetupMessages.PlaceFromHere}
            </button>
          </p>
          <Field label="Latitude" htmlFor="b-lat" error={errors.latitude?.message}><Input id="b-lat" inputMode="decimal" placeholder="12.9716" aria-invalid={!!errors.latitude} {...register('latitude')} /></Field>
          <Field label="Longitude" htmlFor="b-lon" error={errors.longitude?.message}><Input id="b-lon" inputMode="decimal" placeholder="77.5946" aria-invalid={!!errors.longitude} {...register('longitude')} /></Field>
          <Field label="Radius (m)" htmlFor="b-rad" error={errors.geofenceRadiusMeters?.message} hint="Empty: no limit">
            <Input id="b-rad" inputMode="numeric" placeholder="200" aria-invalid={!!errors.geofenceRadiusMeters} {...register('geofenceRadiusMeters')} />
          </Field>
        </fieldset>
      </form>
    </Modal>
  );
}

function BranchesContent() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useBranches({ pageNumber: page, pageSize: PAGE_SIZE, searchTerm: searchTerm || undefined });
  const refresh = useRefreshMasters();
  const canManage = useHasPermission(Permissions.BranchesManage);
  const [modal, setModal] = useState<{ open: boolean; editing: Branch | null }>({ open: false, editing: null });
  const [deleting, setDeleting] = useState<Branch | null>(null);

  const columns: Column<Branch>[] = [
    { key: 'code', header: 'Code', cell: (b) => <code className="text-xs">{b.code}</code> },
    {
      key: 'name',
      header: 'Branch',
      cell: (b) => (
        <span className="flex items-center gap-2 font-medium text-slate-900 dark:text-slate-100">
          {b.name}
          {b.isHeadOffice && <Badge tone="info">Head office</Badge>}
        </span>
      ),
    },
    { key: 'location', header: 'Location', cell: (b) => b.location },
    {
      key: 'state',
      header: 'State',
      cell: (b) => (
        <span className="flex items-center gap-2">
          {stateLabel(b.state)}
          {hasProfessionalTax(b.state) && <Badge tone="neutral">PT</Badge>}
        </span>
      ),
    },
    { key: 'tz', header: 'Time zone', cell: (b) => b.timezone.replace(/_/g, ' ') },
    { key: 'place', header: 'Check-in place', cell: (b) => (b.latitude == null ? <span className="text-slate-400">Not set</span>
      : b.geofenceRadiusMeters ? `Within ${b.geofenceRadiusMeters} m` : 'Set, no limit') },
    { key: 'status', header: 'Status', cell: (b) => <Badge tone={b.isActive ? 'success' : 'neutral'}>{b.isActive ? 'Active' : 'Inactive'}</Badge> },
    {
      key: 'actions',
      header: '',
      className: 'w-24',
      cell: (b) => (canManage ? <RowActions label={b.name} onEdit={() => setModal({ open: true, editing: b })} onDelete={() => setDeleting(b)} /> : null),
    },
  ];

  return (
    <>
      <PageHeader
        title="Branches"
        description="Offices and work locations of the active company."
        actions={canManage && <Button onClick={() => setModal({ open: true, editing: null })}><Plus className="h-4 w-4" /> Add branch</Button>}
      />
      <CompanyNote />
      <Card>
        <div className="border-b border-slate-200 p-4 dark:border-slate-800">
          <div className="relative max-w-md">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Search branches" placeholder="Search by name, code or location" className="pl-9" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </div>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(b) => b.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={canManage ? (b) => setModal({ open: true, editing: b }) : undefined}
          empty={<EmptyState title={searchTerm ? 'No branches match' : 'No branches yet'} description={searchTerm ? undefined : 'Every employee works from a branch. Add at least one.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <BranchModal open={modal.open} onOpenChange={(open) => setModal((m) => ({ ...m, open }))} editing={modal.editing} />
      <ConfirmModal
        open={!!deleting}
        onOpenChange={(v) => !v && setDeleting(null)}
        title={`Delete ${deleting?.name}?`}
        description="Only a branch with no employees can be deleted."
        confirmLabel="Delete"
        danger
        onConfirm={async () => {
          try {
            await svc.deleteBranch(deleting!.id);
          } catch (e) {
            toast.error(CompanySetupMessages.CouldNotDeleteBranch, setupErrorMessage(e, 'delete'));
            throw e;
          }
          toast.success(CompanySetupMessages.BranchDeleted);
          await refresh();
        }}
      />
    </>
  );
}

export default function BranchesPage() {
  return (
    <SetupGuard module={ModuleCodes.Branches} permission={Permissions.BranchesView}>
      <BranchesContent />
    </SetupGuard>
  );
}
