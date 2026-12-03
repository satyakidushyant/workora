import { z } from 'zod';

const code = z.string().trim().min(1, 'Required').max(50).regex(/^[A-Za-z0-9_-]+$/, 'Letters, digits, - and _ only');
const optionalId = z.number().int().positive().nullable();

export const departmentSchema = z.object({
  code,
  name: z.string().trim().min(1, 'Required').max(200),
  parentDepartmentId: optionalId,
});
export type DepartmentForm = z.infer<typeof departmentSchema>;

export const designationSchema = z.object({
  departmentId: z.number({ error: 'Choose a department' }).int().positive('Choose a department'),
  title: z.string().trim().min(1, 'Required').max(200),
  level: z.number({ error: 'Enter a level' }).int('Whole number').min(1, 'At least 1').max(99),
  grade: z.string().trim().max(20).optional(),
  description: z.string().trim().max(500).optional(),
});
export type DesignationForm = z.infer<typeof designationSchema>;

export const branchSchema = z.object({
  name: z.string().trim().min(1, 'Required').max(200),
  code,
  location: z.string().trim().min(1, 'Required').max(200),
  address: z.string().trim().max(500).optional(),
  timezone: z.string().min(1, 'Choose a time zone'),
  isHeadOffice: z.boolean(),
});
export type BranchForm = z.infer<typeof branchSchema>;
