import { z } from 'zod';
import { PlanLimits as L, PlanMessages as M } from '@/features/platform/messages';

const whole = (min: number, max: number, range: string) =>
  z.number({ error: M.WholeNumber }).int(M.WholeNumber).min(min, range).max(max, range);

/** The plan form (FR-01.1); limits match the API. */
export const planSchema = z.object({
  name: z.string().trim().min(1, M.Required).max(L.NameMax, M.NameMax),
  code: z.string().trim().max(L.CodeMax, M.CodeRule).regex(/^[A-Za-z0-9_-]*$/, M.CodeRule),
  description: z.string().trim().max(L.DescriptionMax, M.DescriptionMax),
  price: z.number({ error: M.Number }).min(0, M.PriceRange).max(L.PriceMax, M.PriceRange),
  billingCycle: z.union([z.literal(1), z.literal(2)]),
  maxEmployees: whole(1, L.EmployeesMax, M.EmployeesRange),
  maxCompanies: whole(1, L.CompaniesMax, M.CompaniesRange),
  trialDays: whole(0, L.TrialDaysMax, M.TrialRange),
  isPublic: z.boolean(),
  modules: z.array(z.string()),
});
export type PlanForm = z.infer<typeof planSchema>;
