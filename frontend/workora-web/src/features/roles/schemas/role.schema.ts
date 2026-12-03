import { z } from 'zod';
import { RoleMessages } from '@/features/roles/messages';

export const roleSchema = z.object({
  name: z.string().trim().min(2, RoleMessages.AtLeast2Characters).max(100),
  description: z.string().trim().max(500).optional(),
});
export type RoleForm = z.infer<typeof roleSchema>;
