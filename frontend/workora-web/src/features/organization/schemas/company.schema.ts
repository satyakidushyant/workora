import { z } from 'zod';

export const companySchema = z.object({
  name: z.string().trim().min(2, 'Enter the company name').max(200),
  code: z.string().trim().min(2, 'At least 2 characters').max(20).regex(/^[A-Za-z0-9_-]+$/, 'Letters, digits, - and _ only'),
  currency: z.string().length(3),
});
export type CompanyValues = z.infer<typeof companySchema>;
