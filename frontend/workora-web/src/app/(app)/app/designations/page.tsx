'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Plus, Search } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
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
import { useDepartments, useDesignations, useRefreshMasters } from '@/features/company-setup/hooks/useCompanySetup';
import { setupErrorMessage, CompanySetupMessages } from '@/features/company-setup/messages';
import { designationSchema, type DesignationForm } from '@/features/company-setup/schemas/company-setup.schema';
import { companySetupService as svc } from '@/features/company-setup/services/company-setup.service';
import type { Department, Designation } from '@/features/company-setup/types';

const PAGE_SIZE = 20;
const fields = ['departmentId', 'title', 'level', 'grade', 'description'] as const;
const toNumber = (v: string) => (v === '' || v == null ? undefined : Number(v));
const toRef = (v: string) => (v === '' || v == null ? undefined : v);

function DesignationModal({ open, onOpenChange, editing, departments, defaultDepartmentId }: {
  open: boolean; onOpenChange: (v: boolean) => void; editing: Designation | null; departments: Department[]; defaultDepartmentId?: string;
}) {
  const refresh = useRefreshMasters();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<DesignationForm>({ resolver: zodResolver(designationSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? { departmentId: editing.departmentId, title: editing.title, level: editing.level, grade: editing.grade ?? '', description: editing.description ?? '' }
      : { departmentId: defaultDepartmentId, title: '', level: 1, grade: '', description: '' } as Partial<DesignationForm>);
  }, [open, editing, defaultDepartmentId, reset]);

  const onSubmit = async (v: DesignationForm) => {
    setFormError(null);
    try {
      const input = { ...v, grade: v.grade || null, description: v.description || null };
      if (editing) await svc.updateDesignation(editing.id, input);
      else await svc.createDesignation(input);
      toast.success(editing ? CompanySetupMessages.DesignationUpdated : CompanySetupMessages.DesignationAdded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, fields);
      setFormError(unmatched ? setupErrorMessage(e) : null);
    }
  };

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={editing ? `Edit ${editing.title}` : 'Add designation'}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="desig-form" loading={isSubmitting}>{editing ? 'Save' : 'Add designation'}</Button></>}
    >
      <form id="desig-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-3">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-3">{formError}</p>}
        <Field label="Department" htmlFor="g-dept" error={errors.departmentId?.message} className="sm:col-span-3">
          <Select id="g-dept" aria-invalid={!!errors.departmentId} {...register('departmentId', { setValueAs: toRef })}>
            <option value="">Choose a department</option>
            {departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </Field>
        <Field label="Title" htmlFor="g-title" error={errors.title?.message} className="sm:col-span-2"><Input id="g-title" aria-invalid={!!errors.title} {...register('title')} /></Field>
        <Field label="Level" htmlFor="g-level" error={errors.level?.message} hint="1 is the most junior.">
          <Input id="g-level" type="number" min={1} max={99} aria-invalid={!!errors.level} {...register('level', { setValueAs: toNumber })} />
        </Field>
        <Field label="Grade" htmlFor="g-grade" error={errors.grade?.message} hint="Optional, e.g. L3 or M1."><Input id="g-grade" {...register('grade')} /></Field>
        <Field label="Description" htmlFor="g-desc" error={errors.description?.message} className="sm:col-span-2"><Textarea id="g-desc" rows={2} {...register('description')} /></Field>
      </form>
    </Modal>
  );
}

function DesignationsContent() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [departmentId, setDepartmentId] = useState<string | undefined>();
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useDesignations({ pageNumber: page, pageSize: PAGE_SIZE, searchTerm: searchTerm || undefined, departmentId });
  const { data: departments } = useDepartments({ pageNumber: 1, pageSize: 100 });
  const refresh = useRefreshMasters();
  const canCreate = useHasPermission(Permissions.DesignationsCreate);
  const canUpdate = useHasPermission(Permissions.DesignationsUpdate);
  const canDelete = useHasPermission(Permissions.DesignationsDelete);
  const [modal, setModal] = useState<{ open: boolean; editing: Designation | null }>({ open: false, editing: null });
  const [deleting, setDeleting] = useState<Designation | null>(null);
  const noDepartments = departments && departments.items.length === 0;

  const columns: Column<Designation>[] = [
    { key: 'title', header: 'Designation', cell: (d) => <span className="font-medium text-slate-900 dark:text-slate-100">{d.title}</span> },
    { key: 'dept', header: 'Department', cell: (d) => d.departmentName ?? '—' },
    { key: 'level', header: 'Level', cell: (d) => d.level, className: 'text-right tabular-nums' },
    { key: 'grade', header: 'Grade', cell: (d) => d.grade ?? '—' },
    { key: 'status', header: 'Status', cell: (d) => <Badge tone={d.isActive ? 'success' : 'neutral'}>{d.isActive ? 'Active' : 'Inactive'}</Badge> },
    {
      key: 'actions',
      header: '',
      className: 'w-24',
      cell: (d) => (
        <RowActions
          label={d.title}
          onEdit={canUpdate ? () => setModal({ open: true, editing: d }) : undefined}
          onDelete={canDelete ? () => setDeleting(d) : undefined}
        />
      ),
    },
  ];

  return (
    <>
      <PageHeader
        title="Designations"
        description="Job titles in each department, with their level and grade."
        actions={canCreate && <Button disabled={noDepartments} onClick={() => setModal({ open: true, editing: null })}><Plus className="h-4 w-4" /> Add designation</Button>}
      />
      <CompanyNote />
      <Card>
        <div className="flex flex-wrap gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <div className="relative min-w-60 flex-1 sm:max-w-md">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Search designations" placeholder="Search by title" className="pl-9" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </div>
          <Select aria-label="Department" className="w-56" value={departmentId ?? ''} onChange={(e) => { setDepartmentId(toRef(e.target.value)); setPage(1); }}>
            <option value="">All departments</option>
            {departments?.items.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(d) => d.id}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={canUpdate ? (d) => setModal({ open: true, editing: d }) : undefined}
          empty={
            <EmptyState
              title={searchTerm || departmentId ? 'No designations match' : 'No designations yet'}
              description={noDepartments ? 'Add a department first; every designation belongs to one.' : undefined}
            />
          }
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <DesignationModal
        open={modal.open}
        onOpenChange={(open) => setModal((m) => ({ ...m, open }))}
        editing={modal.editing}
        departments={departments?.items ?? []}
        defaultDepartmentId={departmentId}
      />
      <ConfirmModal
        open={!!deleting}
        onOpenChange={(v) => !v && setDeleting(null)}
        title={`Delete ${deleting?.title}?`}
        description="Only a designation that no employee holds can be deleted."
        confirmLabel="Delete"
        danger
        onConfirm={async () => {
          try {
            await svc.deleteDesignation(deleting!.id);
          } catch (e) {
            toast.error(CompanySetupMessages.CouldNotDeleteDesignation, setupErrorMessage(e, 'delete'));
            throw e;
          }
          toast.success(CompanySetupMessages.DesignationDeleted);
          await refresh();
        }}
      />
    </>
  );
}

export default function DesignationsPage() {
  return (
    <SetupGuard module={ModuleCodes.Designations} permission={Permissions.DesignationsView}>
      <DesignationsContent />
    </SetupGuard>
  );
}
