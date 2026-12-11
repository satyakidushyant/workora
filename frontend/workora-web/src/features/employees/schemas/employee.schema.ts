import { z } from 'zod';
import { uuidRef } from '@workora/shared/validations/ids';
import { EmployeeMessages } from '@/features/employees/messages';

const id = (message: string) => z.number({ error: message }).int().positive(message);
const date = (message: string) => z.string().regex(/^\d{4}-\d{2}-\d{2}$/, message);

export const employeeSchema = z
  .object({
    firstName: z.string().trim().min(1, EmployeeMessages.Required).max(100),
    lastName: z.string().trim().min(1, EmployeeMessages.Required).max(100),
    email: z.email(EmployeeMessages.EnterValidEmail),
    phone: z.string().trim().max(20).regex(/^[0-9+\-\s()]*$/, EmployeeMessages.DigitsSpacesAndOnly).optional(),
    nationalId: z.string().trim().min(4, EmployeeMessages.EnterNationalID).max(50),
    dateOfBirth: date(EmployeeMessages.EnterDateOfBirth),
    gender: id(EmployeeMessages.ChooseGender),
    maritalStatus: id(EmployeeMessages.ChooseMaritalStatus),
    hireDate: date(EmployeeMessages.EnterHireDate),
    departmentId: uuidRef(EmployeeMessages.ChooseDepartment),
    designationId: uuidRef(EmployeeMessages.ChooseDesignation),
    branchId: uuidRef(EmployeeMessages.ChooseBranch),
    employmentType: id(EmployeeMessages.ChooseEmploymentType),
    managerId: z.number().int().positive().nullable().optional(),
    address: z.string().trim().max(500).optional(),
  })
  .refine((v) => v.dateOfBirth < v.hireDate, { path: ['hireDate'], message: EmployeeMessages.HireDateMustBeAfter });

export type EmployeeForm = z.infer<typeof employeeSchema>;

const optionalText = (max: number) => z.string().trim().max(max).optional();

/** Personal details and manager (PUT /employees/{id}). Email, national ID and hire date are fixed after creation. */
export const updateEmployeeSchema = z.object({
  firstName: z.string().trim().min(1, EmployeeMessages.Required).max(100),
  lastName: z.string().trim().min(1, EmployeeMessages.Required).max(100),
  phone: z.string().trim().max(20).regex(/^[0-9+\-\s()]*$/, EmployeeMessages.DigitsSpacesAndOnly).optional(),
  dateOfBirth: date(EmployeeMessages.EnterDateOfBirth),
  gender: id(EmployeeMessages.ChooseGender),
  maritalStatus: id(EmployeeMessages.ChooseMaritalStatus),
  managerId: z.number().int().positive().nullable(),
  address: optionalText(500),
});
export type UpdateEmployeeForm = z.infer<typeof updateEmployeeSchema>;

/** Transfer and rehire. */
export const placementSchema = z.object({
  departmentId: uuidRef(EmployeeMessages.ChooseDepartment),
  designationId: uuidRef(EmployeeMessages.ChooseDesignation),
  branchId: uuidRef(EmployeeMessages.ChooseBranch),
  managerId: z.number().int().positive().nullable(),
  notes: optionalText(500),
});
export type PlacementForm = z.infer<typeof placementSchema>;

export const promoteSchema = z.object({
  newDesignationId: uuidRef(EmployeeMessages.ChooseNewDesignation),
  remarks: optionalText(500),
});
export type PromoteForm = z.infer<typeof promoteSchema>;

export const terminateSchema = z.object({
  terminationDate: date(EmployeeMessages.EnterLastWorkingDay),
  reason: z.string().trim().min(3, EmployeeMessages.GiveShortReason).max(500),
});
export type TerminateForm = z.infer<typeof terminateSchema>;

export const emergencyContactSchema = z.object({
  name: z.string().trim().min(1, EmployeeMessages.Required).max(150),
  relationship: z.string().trim().min(1, EmployeeMessages.Required).max(100),
  phoneNumber: z.string().trim().min(5, EmployeeMessages.EnterPhoneNumber).max(50).regex(/^[0-9+\-\s()]+$/, EmployeeMessages.DigitsSpacesAndOnly),
  alternativePhoneNumber: z.string().trim().max(50).regex(/^[0-9+\-\s()]*$/, EmployeeMessages.DigitsSpacesAndOnly).optional(),
  isPrimary: z.boolean(),
});
export type EmergencyContactForm = z.infer<typeof emergencyContactSchema>;

export const bankDetailSchema = z.object({
  bankName: z.string().trim().min(1, EmployeeMessages.Required).max(150),
  accountHolderName: z.string().trim().min(1, EmployeeMessages.Required).max(150),
  accountNumber: z.string().trim().min(4, EmployeeMessages.EnterAccountNumber).max(100).regex(/^[0-9A-Za-z\s-]+$/, EmployeeMessages.LettersDigitsSpacesAndOnly),
  branchCode: optionalText(50),
  swiftCode: z.string().trim().max(11).regex(/^([A-Za-z0-9]{8}|[A-Za-z0-9]{11})?$/, EmployeeMessages.SWIFTCodesHave8Or).optional(),
  isPrimary: z.boolean(),
  currentPassword: z.string().min(1, EmployeeMessages.EnterYourPassword),
});
export type BankDetailForm = z.infer<typeof bankDetailSchema>;
