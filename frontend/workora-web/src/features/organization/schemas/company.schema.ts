import { z } from 'zod';
import { OrganizationMessages } from '@/features/organization/messages';

export const companySchema = z.object({
  name: z.string().trim().min(2, OrganizationMessages.EnterCompanyName).max(200),
  code: z.string().trim().min(2, OrganizationMessages.AtLeast2Characters).max(20).regex(/^[A-Za-z0-9_-]+$/, OrganizationMessages.LettersDigitsAndOnly),
  currency: z.string().length(3),
});
export type CompanyValues = z.infer<typeof companySchema>;
