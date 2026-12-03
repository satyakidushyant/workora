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
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { RowActions } from '@/features/company-setup/components/row-actions';
import { CompanyNote, SetupGuard } from '@/features/company-setup/components/setup-layout';
import { useActiveCompanyRecord, useDepartments, useRefreshMasters } from '@/features/company-setup/hooks/useCompanySetup';
import { setupErrorMessage, CompanySetupMessages } from '@/features/company-setup/messages';
import { departmentSchema, type DepartmentForm } from '@/features/company-setup/schemas/company-setup.schema';
import { companySetupService as svc } from '@/features/company-setup/services/company-setup.service';
import type { Department } from '@/features/company-setup/types';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';

const PAGE_SIZE = 20;
const fields = ['code', 'name', 'parentDepartmentId'] as const;

function DepartmentModal({ open, onOpenChange, editing, all }: {
  open: boolean; onOpenChange: (v: boolean) => void; editing: Department | null; all: Department[];
}) {
  const refresh = useRefreshMasters();
  const { data: company } = useActiveCompanyRecord();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<DepartmentForm>({ resolver: zodResolver(departmentSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing ? { code: editing.code, name: editing.name, parentDepartmentId: editing.parentDepartmentId } : { code: '', name: '', parentDepartmentId: null });
  }, [open, editing, reset]);

  const onSubmit = async (v: DepartmentForm) => {
    setFormError(null);
    try {
      const input = { ...v, code: v.code.toUpperCase(), headEmployeeId: editing?.headEmployeeId ?? null };
      if (editing) await svc.updateDepartment(editing.id, input);
      else if (company) await svc.createDepartment(company.id, input);
      else throw new Error('The active company could not be loaded.');
      toast.success(editing ? CompanySetupMessages.DepartmentUpdated : CompanySetupMessages.DepartmentAdded);
      await refresh();
      onOpenChange(false);
    } catch (e) {
      const unmatched = applyServerErrors(e, setError, fields);
      setFormError(unmatched ? setupErrorMessage(e) : null);
    }
  };

  // A department can't be its own parent.
  const parents = all.filter((d) => d.id !== editing?.id);

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={editing ? `Edit ${editing.name}` : 'Add department'}
      footer={<><Button variant="secondary" onClick={() => onOpenChange(false)}>Cancel</Button><Button type="submit" form="dept-form" loading={isSubmitting}>{editing ? 'Save' : 'Add department'}</Button></>}
    >
      <form id="dept-form" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-3">
        {formError && <p role="alert" className="text-sm text-red-600 sm:col-span-3">{formError}</p>}
        <Field label="Code" htmlFor="d-code" error={errors.code?.message}><Input id="d-code" className="uppercase" aria-invalid={!!errors.code} {...register('code')} /></Field>
        <Field label="Name" htmlFor="d-name" error={errors.name?.message} className="sm:col-span-2"><Input id="d-name" aria-invalid={!!errors.name} {...register('name')} /></Field>
        <Field label="Parent department" htmlFor="d-parent" error={errors.parentDepartmentId?.message} className="sm:col-span-3" hint="Optional. Use it to build the org structure.">
          <Select id="d-parent" {...register('parentDepartmentId', { setValueAs: (v: string) => (v === '' || v == null ? null : Number(v)) })}>
            <option value="">None (top level)</option>
            {parents.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </Field>
      </form>
    </Modal>
  );
}

function DepartmentsContent() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useDepartments({ pageNumber: page, pageSize: PAGE_SIZE, searchTerm: searchTerm || undefined });
  const { data: all } = useDepartments({ pageNumber: 1, pageSize: 100 });
  const refresh = useRefreshMasters();
  const canCreate = useHasPermission(Permissions.DepartmentsCreate);
  const canUpdate = useHasPermission(Permissions.DepartmentsUpdate);
  const canDelete = useHasPermission(Permissions.DepartmentsDelete);
  const [modal, setModal] = useState<{ open: boolean; editing: Department | null }>({ open: false, editing: null });
  const [deleting, setDeleting] = useState<Department | null>(null);

  const columns: Column<Department>[] = [
    { key: 'code', header: 'Code', cell: (d) => <code className="text-xs">{d.code}</code> },
    { key: 'name', header: 'Department', cell: (d) => <span className="font-medium text-slate-900 dark:text-slate-100">{d.name}</span> },
    { key: 'parent', header: 'Parent', cell: (d) => d.parentDepartmentName ?? '—' },
    { key: 'designations', header: 'Designations', cell: (d) => d.designationsCount, className: 'text-right tabular-nums' },
    { key: 'status', header: 'Status', cell: (d) => <Badge tone={d.isActive ? 'success' : 'neutral'}>{d.isActive ? 'Active' : 'Inactive'}</Badge> },
    {
      key: 'actions',
      header: '',
      className: 'w-24',
      cell: (d) => (
        <RowActions
          label={d.name}
          onEdit={canUpdate ? () => setModal({ open: true, editing: d }) : undefined}
          onDelete={canDelete ? () => setDeleting(d) : undefined}
        />
      ),
    },
  ];

  return (
    <>
      <PageHeader
        title="Departments"
        description="Teams in the active company. Employees and designations belong to a department."
        actions={canCreate && <Button onClick={() => setModal({ open: true, editing: null })}><Plus className="h-4 w-4" /> Add department</Button>}
      />
      <CompanyNote />
      <Card>
        <div className="border-b border-slate-200 p-4 dark:border-slate-800">
          <div className="relative max-w-md">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Search departments" placeholder="Search by name or code" className="pl-9" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </div>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(d) => d.uuid}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={canUpdate ? (d) => setModal({ open: true, editing: d }) : undefined}
          empty={<EmptyState title={searchTerm ? 'No departments match' : 'No departments yet'} description={searchTerm ? undefined : 'Add departments before adding employees.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <DepartmentModal open={modal.open} onOpenChange={(open) => setModal((m) => ({ ...m, open }))} editing={modal.editing} all={all?.items ?? []} />
      <ConfirmModal
        open={!!deleting}
        onOpenChange={(v) => !v && setDeleting(null)}
        title={`Delete ${deleting?.name}?`}
        description="Only a department with no employees, designations or sub-departments can be deleted."
        confirmLabel="Delete"
        danger
        onConfirm={async () => {
          try {
            await svc.deleteDepartment(deleting!.id);
          } catch (e) {
            toast.error(CompanySetupMessages.CouldNotDeleteDepartment, setupErrorMessage(e, 'delete'));
            throw e;
          }
          toast.success(CompanySetupMessages.DepartmentDeleted);
          await refresh();
        }}
      />
    </>
  );
}

export default function DepartmentsPage() {
  return (
    <SetupGuard module={ModuleCodes.Departments} permission={Permissions.DepartmentsView}>
      <DepartmentsContent />
    </SetupGuard>
  );
}
