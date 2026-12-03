import { z } from 'zod';

export const roleSchema = z.object({
  name: z.string().trim().min(2, 'At least 2 characters').max(100),
  description: z.string().trim().max(500).optional(),
});
export type RoleForm = z.infer<typeof roleSchema>;
