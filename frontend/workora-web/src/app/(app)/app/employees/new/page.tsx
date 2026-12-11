'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { ErrorCodes } from '@workora/shared/constants/error-codes';
import { Permissions } from '@workora/shared/constants/permissions';
import { ManagerSelect } from '@/features/employees/components/manager-select';
import { useLookup } from '@/features/employees/hooks/useEmployees';
import { employeeSchema, type EmployeeForm } from '@/features/employees/schemas/employee.schema';
import { employeesService } from '@/features/employees/services/employees.service';
import { EmploymentType, Gender, MaritalStatus } from '@/features/employees/types';
import { ApiError } from '@workora/shared/lib/api-error';
import { applyServerErrors } from '@workora/shared/lib/form-errors';
import { clearDataCache } from '@workora/shared/lib/navigation';
import { toast } from '@workora/shared/store/toast.store';
import { EmployeeMessages } from '@/features/employees/messages';

const fields = Object.keys(employeeSchema.shape);

function Options({ map }: { map: Record<number, string> }) {
  return <>{Object.entries(map).map(([value, label]) => <option key={value} value={value}>{label}</option>)}</>;
}

function NewEmployeeForm() {
  const router = useRouter();
  const [formError, setFormError] = useState<string | null>(null);
  const { data: departments } = useLookup('departments');
  const { data: designations } = useLookup('designations');
  const { data: branches } = useLookup('branches');
  const { register, control, handleSubmit, setError, watch, formState: { errors, isSubmitting } } = useForm<EmployeeForm>({
    resolver: zodResolver(employeeSchema),
    defaultValues: { employmentType: 1, managerId: null, gender: undefined, hireDate: new Date().toISOString().slice(0, 10) },
  });
  const departmentId = watch('departmentId');
  const designationOptions = designations?.filter((d) => !departmentId || d.departmentId === departmentId);
  const num = { setValueAs: (v: string) => (v === '' ? undefined : Number(v)) };
  const ref = { setValueAs: (v: string) => (v === '' ? undefined : v) };

  const onSubmit = async (values: EmployeeForm) => {
    setFormError(null);
    try {
      const employee = await employeesService.create({ ...values, phone: values.phone || undefined, address: values.address || undefined });
      clearDataCache();
      toast.success(EmployeeMessages.EmployeeAdded, `${employee.fullName} (${employee.employeeCode})`);
      router.push(`/app/employees/${employee.id}`);
    } catch (e) {
      const apiError = ApiError.from(e);
      if (apiError.errorCode === ErrorCodes.PlanSeatCapExceeded) {
        setFormError(EmployeeMessages.YourPlanHasNoEmployee);
        return;
      }
      setFormError(applyServerErrors(e, setError, fields));
    }
  };

  return (
    <>
      <PageHeader title="Add employee" />
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-6">
        {formError && <Alert tone="danger" title={formError} />}
        <Card>
          <CardHeader title="Personal details" />
          <CardBody className="grid gap-4 sm:grid-cols-2">
            <Field label="First name" htmlFor="firstName" error={errors.firstName?.message}><Input id="firstName" aria-invalid={!!errors.firstName} {...register('firstName')} /></Field>
            <Field label="Last name" htmlFor="lastName" error={errors.lastName?.message}><Input id="lastName" aria-invalid={!!errors.lastName} {...register('lastName')} /></Field>
            <Field label="Work email" htmlFor="email" error={errors.email?.message}><Input id="email" type="email" aria-invalid={!!errors.email} {...register('email')} /></Field>
            <Field label="Phone" htmlFor="phone" error={errors.phone?.message}><Input id="phone" type="tel" {...register('phone')} /></Field>
            <Field label="National ID" htmlFor="nationalId" error={errors.nationalId?.message} hint="Aadhaar, passport or similar"><Input id="nationalId" aria-invalid={!!errors.nationalId} {...register('nationalId')} /></Field>
            <Field label="Date of birth" htmlFor="dateOfBirth" error={errors.dateOfBirth?.message}><Input id="dateOfBirth" type="date" aria-invalid={!!errors.dateOfBirth} {...register('dateOfBirth')} /></Field>
            <Field label="Gender" htmlFor="gender" error={errors.gender?.message}>
              <Select id="gender" defaultValue="" aria-invalid={!!errors.gender} {...register('gender', num)}><option value="">Choose</option><Options map={Gender} /></Select>
            </Field>
            <Field label="Marital status" htmlFor="maritalStatus" error={errors.maritalStatus?.message}>
              <Select id="maritalStatus" defaultValue="" aria-invalid={!!errors.maritalStatus} {...register('maritalStatus', num)}><option value="">Choose</option><Options map={MaritalStatus} /></Select>
            </Field>
            <Field label="Address" htmlFor="address" error={errors.address?.message} className="sm:col-span-2"><Textarea id="address" {...register('address')} /></Field>
          </CardBody>
        </Card>
        <Card>
          <CardHeader title="Employment" />
          <CardBody className="grid gap-4 sm:grid-cols-2">
            <Field label="Hire date" htmlFor="hireDate" error={errors.hireDate?.message}><Input id="hireDate" type="date" aria-invalid={!!errors.hireDate} {...register('hireDate')} /></Field>
            <Field label="Employment type" htmlFor="employmentType" error={errors.employmentType?.message}>
              <Select id="employmentType" {...register('employmentType', num)}><Options map={EmploymentType} /></Select>
            </Field>
            <Field label="Department" htmlFor="departmentId" error={errors.departmentId?.message}>
              <Select id="departmentId" defaultValue="" aria-invalid={!!errors.departmentId} {...register('departmentId', ref)}>
                <option value="">Choose</option>
                {departments?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
              </Select>
            </Field>
            <Field label="Designation" htmlFor="designationId" error={errors.designationId?.message}>
              <Select id="designationId" defaultValue="" aria-invalid={!!errors.designationId} {...register('designationId', ref)}>
                <option value="">Choose</option>
                {designationOptions?.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
              </Select>
            </Field>
            <Field label="Branch" htmlFor="branchId" error={errors.branchId?.message}>
              <Select id="branchId" defaultValue="" aria-invalid={!!errors.branchId} {...register('branchId', ref)}>
                <option value="">Choose</option>
                {branches?.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
              </Select>
            </Field>
            <Field label="Reports to" htmlFor="managerId" hint="Optional.">
              <Controller control={control} name="managerId" render={({ field }) => <ManagerSelect id="managerId" value={field.value ?? null} onChange={field.onChange} />} />
            </Field>
          </CardBody>
        </Card>
        <div className="flex justify-end gap-2">
          <Button type="button" variant="secondary" onClick={() => router.back()}>Cancel</Button>
          <Button type="submit" loading={isSubmitting}>Add employee</Button>
        </div>
      </form>
    </>
  );
}

export default function NewEmployeePage() {
  return (
    <RequirePermission permission={Permissions.EmployeesCreate}>
      <NewEmployeeForm />
    </RequirePermission>
  );
}
