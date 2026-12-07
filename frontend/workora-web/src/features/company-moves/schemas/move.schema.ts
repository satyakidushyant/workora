import { z } from 'zod';
import { CompanyMoveMessages as Msg } from '../messages';

const id = (message: string) => z.number({ error: message }).int().positive(message);

export const moveSchema = z.object({
  targetCompanyId: id(Msg.ChooseCompanyError),
  moveDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, Msg.ChooseDate),
  departmentId: id(Msg.ChooseDepartment),
  designationId: id(Msg.ChooseDesignation),
  branchId: id(Msg.ChooseBranch),
  managerId: z.number().int().positive().nullable(),
  salaryStructureId: z.number().int().positive().nullable(),
  baseSalary: z.number().positive(Msg.SalaryPositive).nullable(),
  reason: z.string().trim().min(1, Msg.EnterReason).max(300, Msg.TooLong),
}).refine((v) => (v.salaryStructureId == null) === (v.baseSalary == null), { path: ['baseSalary'], message: Msg.SalaryBoth });

export type MoveForm = z.infer<typeof moveSchema>;
