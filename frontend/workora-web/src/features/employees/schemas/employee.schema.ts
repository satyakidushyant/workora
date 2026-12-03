import { z } from 'zod';

const id = (message: string) => z.number({ error: message }).int().positive(message);
const date = (message: string) => z.string().regex(/^\d{4}-\d{2}-\d{2}$/, message);

export const employeeSchema = z
  .object({
    firstName: z.string().trim().min(1, 'Required').max(100),
    lastName: z.string().trim().min(1, 'Required').max(100),
    email: z.email('Enter a valid email'),
    phone: z.string().trim().max(20).regex(/^[0-9+\-\s()]*$/, 'Digits, spaces and + - ( ) only').optional(),
    nationalId: z.string().trim().min(4, 'Enter the national ID').max(50),
    dateOfBirth: date('Enter the date of birth'),
    gender: id('Choose a gender'),
    maritalStatus: id('Choose a marital status'),
    hireDate: date('Enter the hire date'),
    departmentId: id('Choose a department'),
    designationId: id('Choose a designation'),
    branchId: id('Choose a branch'),
    employmentType: id('Choose an employment type'),
    managerId: z.number().int().positive().nullable().optional(),
    address: z.string().trim().max(500).optional(),
  })
  .refine((v) => v.dateOfBirth < v.hireDate, { path: ['hireDate'], message: 'Hire date must be after the date of birth' });

export type EmployeeForm = z.infer<typeof employeeSchema>;

const optionalText = (max: number) => z.string().trim().max(max).optional();

/** Personal details and manager (PUT /employees/{id}). Email, national ID and hire date are fixed after creation. */
export const updateEmployeeSchema = z.object({
  firstName: z.string().trim().min(1, 'Required').max(100),
  lastName: z.string().trim().min(1, 'Required').max(100),
  phone: z.string().trim().max(20).regex(/^[0-9+\-\s()]*$/, 'Digits, spaces and + - ( ) only').optional(),
  dateOfBirth: date('Enter the date of birth'),
  gender: id('Choose a gender'),
  maritalStatus: id('Choose a marital status'),
  managerId: z.number().int().positive().nullable(),
  address: optionalText(500),
});
export type UpdateEmployeeForm = z.infer<typeof updateEmployeeSchema>;

/** Transfer and rehire. */
export const placementSchema = z.object({
  departmentId: id('Choose a department'),
  designationId: id('Choose a designation'),
  branchId: id('Choose a branch'),
  managerId: z.number().int().positive().nullable(),
  notes: optionalText(500),
});
export type PlacementForm = z.infer<typeof placementSchema>;

export const promoteSchema = z.object({
  newDesignationId: id('Choose the new designation'),
  remarks: optionalText(500),
});
export type PromoteForm = z.infer<typeof promoteSchema>;

export const terminateSchema = z.object({
  terminationDate: date('Enter the last working day'),
  reason: z.string().trim().min(3, 'Give a short reason').max(500),
});
export type TerminateForm = z.infer<typeof terminateSchema>;

export const emergencyContactSchema = z.object({
  name: z.string().trim().min(1, 'Required').max(150),
  relationship: z.string().trim().min(1, 'Required').max(100),
  phoneNumber: z.string().trim().min(5, 'Enter a phone number').max(50).regex(/^[0-9+\-\s()]+$/, 'Digits, spaces and + - ( ) only'),
  alternativePhoneNumber: z.string().trim().max(50).regex(/^[0-9+\-\s()]*$/, 'Digits, spaces and + - ( ) only').optional(),
  isPrimary: z.boolean(),
});
export type EmergencyContactForm = z.infer<typeof emergencyContactSchema>;

export const bankDetailSchema = z.object({
  bankName: z.string().trim().min(1, 'Required').max(150),
  accountHolderName: z.string().trim().min(1, 'Required').max(150),
  accountNumber: z.string().trim().min(4, 'Enter the account number').max(100).regex(/^[0-9A-Za-z\s-]+$/, 'Letters, digits, spaces and - only'),
  branchCode: optionalText(50),
  swiftCode: z.string().trim().max(11).regex(/^([A-Za-z0-9]{8}|[A-Za-z0-9]{11})?$/, 'SWIFT codes have 8 or 11 characters').optional(),
  isPrimary: z.boolean(),
});
export type BankDetailForm = z.infer<typeof bankDetailSchema>;
