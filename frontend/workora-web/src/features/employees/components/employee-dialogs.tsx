'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { toast } from '@workora/shared/store/toast.store';
import { useLookup, useRefreshEmployees } from '../hooks/useEmployees';
import {
  bankDetailSchema, emergencyContactSchema, placementSchema, promoteSchema, terminateSchema, updateEmployeeSchema,
  type BankDetailForm, type EmergencyContactForm, type PlacementForm, type PromoteForm, type TerminateForm, type UpdateEmployeeForm,
} from '../schemas/employee.schema';
import { employeesService as svc } from '../services/employees.service';
import { Gender, MaritalStatus, type BankDetail, type EmergencyContact, type EmployeeDetail } from '../types';
import { ManagerSelect } from './manager-select';
import { EmployeeMessages } from '@/features/employees/messages';

const num = { setValueAs: (v: string) => (v === '' || v == null ? undefined : Number(v)) };
/** A select's uuid value (department, designation, branch); the "Choose" option is ''. */
const ref = { setValueAs: (v: string) => (v === '' || v == null ? undefined : v) };
const today = () => new Date().toISOString().slice(0, 10);

function Options({ map }: { map: Record<number, string> }) {
  return <>{Object.entries(map).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</>;
}

interface DialogProps { employee: EmployeeDetail; open: boolean; onOpenChange: (v: boolean) => void }

function Footer({ form, label, busy, onCancel, danger }: { form: string; label: string; busy: boolean; onCancel: () => void; danger?: boolean }) {
  return (
    <>
      <Button variant="secondary" onClick={onCancel}>Cancel</Button>
      <Button type="submit" form={form} loading={busy} variant={danger ? 'danger' : 'primary'}>{label}</Button>
    </>
  );
}

/** Personal details and reporting manager. */
export function EditEmployeeDialog({ employee: e, open, onOpenChange }: DialogProps) {
  const refresh = useRefreshEmployees();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<UpdateEmployeeForm>({ resolver: zodResolver(updateEmployeeSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset({
      firstName: e.firstName, lastName: e.lastName, phone: e.phone ?? '', dateOfBirth: e.dateOfBirth.slice(0, 10),
      gender: e.gender, maritalStatus: e.maritalStatus, managerId: e.managerId, address: e.address ?? '',
    });
  }, [open, e, reset]);

  const onSubmit = async (v: UpdateEmployeeForm) => {
    setFormError(null);
    try {
      await svc.update(e.id, { ...v, phone: v.phone || null, address: v.address || null, version: e.version });
      toast.success(EmployeeMessages.EmployeeUpdated);
      await refresh();
      onOpenChange(false);
    } catch (err) {
      setFormError(applyServerErrors(err, setError, Object.keys(updateEmployeeSchema.shape)));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`Edit ${e.fullName}`} description="Email, national ID and hire date can't be changed here."
      footer={<Footer form="emp-edit" label="Save" busy={isSubmitting} onCancel={() => onOpenChange(false)} />}>
      <form id="emp-edit" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <div className="sm:col-span-2"><Alert tone="danger" title={formError} /></div>}
        <Field label="First name" htmlFor="ee-first" error={errors.firstName?.message}><Input id="ee-first" aria-invalid={!!errors.firstName} {...register('firstName')} /></Field>
        <Field label="Last name" htmlFor="ee-last" error={errors.lastName?.message}><Input id="ee-last" aria-invalid={!!errors.lastName} {...register('lastName')} /></Field>
        <Field label="Phone" htmlFor="ee-phone" error={errors.phone?.message}><Input id="ee-phone" type="tel" {...register('phone')} /></Field>
        <Field label="Date of birth" htmlFor="ee-dob" error={errors.dateOfBirth?.message}><Input id="ee-dob" type="date" {...register('dateOfBirth')} /></Field>
        <Field label="Gender" htmlFor="ee-gender" error={errors.gender?.message}><Select id="ee-gender" {...register('gender', num)}><Options map={Gender} /></Select></Field>
        <Field label="Marital status" htmlFor="ee-marital" error={errors.maritalStatus?.message}><Select id="ee-marital" {...register('maritalStatus', num)}><Options map={MaritalStatus} /></Select></Field>
        <Field label="Reports to" htmlFor="ee-manager" error={errors.managerId?.message} className="sm:col-span-2">
          <Controller control={control} name="managerId" render={({ field }) => (
            <ManagerSelect id="ee-manager" value={field.value ?? null} onChange={field.onChange} excludeId={e.id} currentName={e.managerName} />
          )} />
        </Field>
        <Field label="Address" htmlFor="ee-address" error={errors.address?.message} className="sm:col-span-2"><Textarea id="ee-address" rows={2} {...register('address')} /></Field>
      </form>
    </Modal>
  );
}

/** Transfer (department, designation, branch, manager) or rehire a former employee. */
export function PlacementDialog({ employee: e, open, onOpenChange, mode }: DialogProps & { mode: 'transfer' | 'rehire' }) {
  const refresh = useRefreshEmployees();
  const { data: departments } = useLookup('departments');
  const { data: designations } = useLookup('designations');
  const { data: branches } = useLookup('branches');
  const [formError, setFormError] = useState<string | null>(null);
  const { register, control, handleSubmit, reset, setError, watch, setValue, formState: { errors, isSubmitting } } = useForm<PlacementForm>({ resolver: zodResolver(placementSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset({ departmentId: e.departmentId, designationId: e.designationId, branchId: e.branchId, managerId: e.managerId, notes: '' });
  }, [open, e, reset]);

  const departmentId = watch('departmentId');
  const options = designations?.filter((d) => !departmentId || d.departmentId === departmentId);

  const onSubmit = async (v: PlacementForm) => {
    setFormError(null);
    const unchanged = v.departmentId === e.departmentId && v.designationId === e.designationId && v.branchId === e.branchId && v.managerId === e.managerId;
    if (mode === 'transfer' && unchanged) {
      setFormError(EmployeeMessages.NothingChangedPickNewDepartment);
      return;
    }
    try {
      const input = { ...v, notes: v.notes || null };
      if (mode === 'transfer') await svc.transfer(e.id, input);
      else await svc.reactivate(e.id, input);
      toast.success(mode === 'transfer' ? EmployeeMessages.EmployeeTransferred : EmployeeMessages.Rehired(e.fullName));
      await refresh();
      onOpenChange(false);
    } catch (err) {
      setFormError(applyServerErrors(err, setError, Object.keys(placementSchema.shape)));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange}
      title={mode === 'transfer' ? `Transfer ${e.fullName}` : `Rehire ${e.fullName}`}
      description={mode === 'transfer' ? 'The change is recorded in the employment history.' : 'The employee becomes active again in this placement.'}
      footer={<Footer form="emp-place" label={mode === 'transfer' ? 'Transfer' : 'Rehire'} busy={isSubmitting} onCancel={() => onOpenChange(false)} />}>
      <form id="emp-place" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <div className="sm:col-span-2"><Alert tone="danger" title={formError} /></div>}
        <Field label="Department" htmlFor="ep-dept" error={errors.departmentId?.message}>
          <Select id="ep-dept" {...register('departmentId', { ...ref, onChange: () => setValue('designationId', undefined as unknown as string) })}>
            <option value="">Choose</option>
            {departments?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </Field>
        <Field label="Designation" htmlFor="ep-desig" error={errors.designationId?.message}>
          <Select id="ep-desig" {...register('designationId', ref)}>
            <option value="">Choose</option>
            {options?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </Field>
        <Field label="Branch" htmlFor="ep-branch" error={errors.branchId?.message}>
          <Select id="ep-branch" {...register('branchId', ref)}>
            <option value="">Choose</option>
            {branches?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </Select>
        </Field>
        <Field label="Reports to" htmlFor="ep-manager" className="sm:col-span-2">
          <Controller control={control} name="managerId" render={({ field }) => (
            <ManagerSelect id="ep-manager" value={field.value ?? null} onChange={field.onChange} excludeId={e.id} currentName={e.managerName} />
          )} />
        </Field>
        <Field label="Notes" htmlFor="ep-notes" error={errors.notes?.message} className="sm:col-span-2"><Textarea id="ep-notes" rows={2} {...register('notes')} /></Field>
      </form>
    </Modal>
  );
}

/** New designation in the same department. */
export function PromoteDialog({ employee: e, open, onOpenChange }: DialogProps) {
  const refresh = useRefreshEmployees();
  const { data: designations } = useLookup('designations');
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<PromoteForm>({ resolver: zodResolver(promoteSchema) });
  const options = designations?.filter((d) => d.departmentId === e.departmentId && d.id !== e.designationId);

  useEffect(() => {
    if (open) { setFormError(null); reset({ remarks: '' }); }
  }, [open, reset]);

  const onSubmit = async (v: PromoteForm) => {
    setFormError(null);
    try {
      await svc.promote(e.id, v.newDesignationId, v.remarks);
      toast.success(EmployeeMessages.Promoted(e.fullName));
      await refresh();
      onOpenChange(false);
    } catch (err) {
      setFormError(applyServerErrors(err, setError, ['newDesignationId', 'remarks']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`Promote ${e.fullName}`} description={`Currently ${e.designationTitle ?? '—'} in ${e.departmentName ?? '—'}. To move departments, use Transfer.`}
      footer={<Footer form="emp-promote" label="Promote" busy={isSubmitting} onCancel={() => onOpenChange(false)} />}>
      <form id="emp-promote" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="New designation" htmlFor="pr-desig" error={errors.newDesignationId?.message}
          hint={options && options.length === 0 ? 'No other designations in this department yet.' : undefined}>
          <Select id="pr-desig" defaultValue="" {...register('newDesignationId', ref)}>
            <option value="">Choose</option>
            {options?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
          </Select>
        </Field>
        <Field label="Remarks" htmlFor="pr-remarks" error={errors.remarks?.message}><Textarea id="pr-remarks" rows={2} {...register('remarks')} /></Field>
      </form>
    </Modal>
  );
}

/** End employment. The record is kept; the employee can be rehired later. */
export function TerminateDialog({ employee: e, open, onOpenChange }: DialogProps) {
  const refresh = useRefreshEmployees();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<TerminateForm>({ resolver: zodResolver(terminateSchema) });

  useEffect(() => {
    if (open) { setFormError(null); reset({ terminationDate: today(), reason: '' }); }
  }, [open, reset]);

  const onSubmit = async (v: TerminateForm) => {
    setFormError(null);
    if (v.terminationDate < e.hireDate.slice(0, 10)) {
      setError('terminationDate', { message: EmployeeMessages.MustBeOnOrAfter });
      return;
    }
    try {
      await svc.terminate(e.id, v.terminationDate, v.reason);
      toast.success(EmployeeMessages.EmploymentEnded(e.fullName));
      await refresh();
      onOpenChange(false);
    } catch (err) {
      setFormError(applyServerErrors(err, setError, ['terminationDate', 'reason']));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={`End employment of ${e.fullName}?`}
      description="The employee is marked as terminated and loses access. Their record and history are kept, and they can be rehired."
      footer={<Footer form="emp-term" label="End employment" busy={isSubmitting} danger onCancel={() => onOpenChange(false)} />}>
      <form id="emp-term" onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        {formError && <Alert tone="danger" title={formError} />}
        <Field label="Last working day" htmlFor="te-date" error={errors.terminationDate?.message}><Input id="te-date" type="date" aria-invalid={!!errors.terminationDate} {...register('terminationDate')} /></Field>
        <Field label="Reason" htmlFor="te-reason" error={errors.reason?.message}><Textarea id="te-reason" rows={2} aria-invalid={!!errors.reason} {...register('reason')} /></Field>
      </form>
    </Modal>
  );
}

export function EmergencyContactDialog({ employee: e, open, onOpenChange, editing }: DialogProps & { editing: EmergencyContact | null }) {
  const refresh = useRefreshEmployees();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<EmergencyContactForm>({ resolver: zodResolver(emergencyContactSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? { name: editing.name, relationship: editing.relationship, phoneNumber: editing.phoneNumber, alternativePhoneNumber: editing.alternativePhoneNumber ?? '', isPrimary: editing.isPrimary }
      : { name: '', relationship: '', phoneNumber: '', alternativePhoneNumber: '', isPrimary: e.emergencyContacts.length === 0 });
  }, [open, editing, e, reset]);

  const onSubmit = async (v: EmergencyContactForm) => {
    setFormError(null);
    try {
      await svc.saveEmergencyContact(e.id, { ...v, id: editing?.id ?? null, alternativePhoneNumber: v.alternativePhoneNumber || null });
      toast.success(editing ? EmployeeMessages.ContactUpdated : EmployeeMessages.ContactAdded);
      await refresh();
      onOpenChange(false);
    } catch (err) {
      setFormError(applyServerErrors(err, setError, Object.keys(emergencyContactSchema.shape)));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={editing ? 'Edit emergency contact' : 'Add emergency contact'}
      footer={<Footer form="emp-contact" label="Save" busy={isSubmitting} onCancel={() => onOpenChange(false)} />}>
      <form id="emp-contact" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <div className="sm:col-span-2"><Alert tone="danger" title={formError} /></div>}
        <Field label="Name" htmlFor="ec-name" error={errors.name?.message}><Input id="ec-name" aria-invalid={!!errors.name} {...register('name')} /></Field>
        <Field label="Relationship" htmlFor="ec-rel" error={errors.relationship?.message}><Input id="ec-rel" placeholder="e.g. Spouse" aria-invalid={!!errors.relationship} {...register('relationship')} /></Field>
        <Field label="Phone" htmlFor="ec-phone" error={errors.phoneNumber?.message}><Input id="ec-phone" type="tel" aria-invalid={!!errors.phoneNumber} {...register('phoneNumber')} /></Field>
        <Field label="Other phone" htmlFor="ec-alt" error={errors.alternativePhoneNumber?.message}><Input id="ec-alt" type="tel" {...register('alternativePhoneNumber')} /></Field>
        <div className="sm:col-span-2"><Checkbox id="ec-primary" label="Primary contact" {...register('isPrimary')} /></div>
      </form>
    </Modal>
  );
}

export function BankDetailDialog({ employee: e, open, onOpenChange, editing }: DialogProps & { editing: BankDetail | null }) {
  const refresh = useRefreshEmployees();
  const [formError, setFormError] = useState<string | null>(null);
  const { register, handleSubmit, reset, setError, formState: { errors, isSubmitting } } = useForm<BankDetailForm>({ resolver: zodResolver(bankDetailSchema) });

  useEffect(() => {
    if (!open) return;
    setFormError(null);
    reset(editing
      ? { bankName: editing.bankName, accountHolderName: editing.accountHolderName, accountNumber: editing.accountNumber, branchCode: editing.branchCode ?? '', swiftCode: editing.swiftCode ?? '', isPrimary: editing.isPrimary, currentPassword: '' }
      : { bankName: '', accountHolderName: e.fullName, accountNumber: '', branchCode: '', swiftCode: '', isPrimary: e.bankDetails.length === 0, currentPassword: '' });
  }, [open, editing, e, reset]);

  const onSubmit = async (v: BankDetailForm) => {
    setFormError(null);
    try {
      await svc.saveBankDetails(e.id, { ...v, id: editing?.id ?? null, branchCode: v.branchCode || null, swiftCode: v.swiftCode ? v.swiftCode.toUpperCase() : null });
      toast.success(editing ? EmployeeMessages.BankAccountUpdated : EmployeeMessages.BankAccountAdded);
      await refresh();
      onOpenChange(false);
    } catch (err) {
      setFormError(applyServerErrors(err, setError, Object.keys(bankDetailSchema.shape)));
    }
  };

  return (
    <Modal open={open} onOpenChange={onOpenChange} title={editing ? 'Edit bank account' : 'Add bank account'} description="Salary is paid to the primary account."
      footer={<Footer form="emp-bank" label="Save" busy={isSubmitting} onCancel={() => onOpenChange(false)} />}>
      <form id="emp-bank" onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-4 sm:grid-cols-2">
        {formError && <div className="sm:col-span-2"><Alert tone="danger" title={formError} /></div>}
        <Field label="Bank" htmlFor="bk-bank" error={errors.bankName?.message}><Input id="bk-bank" aria-invalid={!!errors.bankName} {...register('bankName')} /></Field>
        <Field label="Account holder" htmlFor="bk-holder" error={errors.accountHolderName?.message}><Input id="bk-holder" aria-invalid={!!errors.accountHolderName} {...register('accountHolderName')} /></Field>
        <Field label="Account number" htmlFor="bk-acc" error={errors.accountNumber?.message}><Input id="bk-acc" autoComplete="off" aria-invalid={!!errors.accountNumber} {...register('accountNumber')} /></Field>
        <Field label="IFSC / branch code" htmlFor="bk-branch" error={errors.branchCode?.message}><Input id="bk-branch" className="uppercase" {...register('branchCode')} /></Field>
        <Field label="SWIFT code" htmlFor="bk-swift" error={errors.swiftCode?.message} hint="Optional, for international transfers."><Input id="bk-swift" className="uppercase" {...register('swiftCode')} /></Field>
        <div className="flex items-end sm:col-span-1"><Checkbox id="bk-primary" label="Primary account" {...register('isPrimary')} /></div>
        <div className="border-t border-slate-100 pt-4 sm:col-span-2">
          <Field label="Your password" htmlFor="bk-password" error={errors.currentPassword?.message} hint="Bank details decide where salary goes, so confirm it's you.">
            <Input id="bk-password" type="password" autoComplete="current-password" aria-invalid={!!errors.currentPassword} {...register('currentPassword')} />
          </Field>
        </div>
      </form>
    </Modal>
  );
}
