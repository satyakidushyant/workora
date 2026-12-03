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
    address: z.string().trim().max(500).optional(),
  })
  .refine((v) => v.dateOfBirth < v.hireDate, { path: ['hireDate'], message: 'Hire date must be after the date of birth' });

export type EmployeeForm = z.infer<typeof employeeSchema>;
