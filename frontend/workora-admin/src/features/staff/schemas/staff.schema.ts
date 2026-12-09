import { z } from 'zod';
import { StaffLimits, StaffMessages as Msg } from '../messages';
import { PlatformRoles } from '../types';

export const inviteStaffSchema = z.object({
  email: z.email(Msg.EnterEmail).max(StaffLimits.EmailMax),
  firstName: z.string().trim().min(1, Msg.EnterFirstName).max(StaffLimits.NameMax, Msg.NameTooLong),
  lastName: z.string().trim().min(1, Msg.EnterLastName).max(StaffLimits.NameMax, Msg.NameTooLong),
  role: z.enum(PlatformRoles, Msg.ChooseRole),
});
export type InviteStaffForm = z.infer<typeof inviteStaffSchema>;
