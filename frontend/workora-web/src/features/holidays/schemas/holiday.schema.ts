import { z } from 'zod';
import { HolidayMessages as Msg } from '../messages';

export const holidaySchema = z.object({
  name: z.string().trim().min(1, Msg.Required).max(150),
  date: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, Msg.ChooseDate),
  type: z.number().int().min(1).max(3),
  branchId: z.number().int().positive().nullable(),
  description: z.string().trim().max(500).optional(),
});
export type HolidayForm = z.infer<typeof holidaySchema>;

export const weeklyOffPolicySchema = z.object({
  name: z.string().trim().min(1, Msg.PolicyNameRequired).max(100),
  days: z.array(z.number().int().min(0).max(6)).min(1, Msg.ChooseOneDay).max(6, Msg.NotEveryDay),
  alternateSaturdays: z.boolean(),
  branchIds: z.array(z.number().int().positive()),
});
export type WeeklyOffPolicyForm = z.infer<typeof weeklyOffPolicySchema>;
