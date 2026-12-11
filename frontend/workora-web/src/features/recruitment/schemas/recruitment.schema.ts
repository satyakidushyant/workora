import { z } from 'zod';
import { uuidRef } from '@workora/shared/validations/ids';
import { RecruitmentMessages as M } from '@/features/recruitment/messages';

const id = (message: string) => z.number({ error: message }).int().positive(message);
const date = (message: string) => z.string().regex(/^\d{4}-\d{2}-\d{2}$/, message);
const optionalText = (max: number) => z.string().trim().max(max).optional();
/** Optional amounts: the form turns an empty input into null. */
const optionalAmount = z.number({ error: M.AmountNotNegative }).min(0, M.AmountNotNegative).nullable();

export const jobSchema = z
  .object({
    title: z.string().trim().min(1, M.EnterJobTitle).max(200),
    departmentId: uuidRef(M.ChooseDepartment),
    employmentType: id(M.ChooseEmploymentType),
    location: z.string().trim().min(1, M.EnterLocation).max(150),
    experienceYearsMin: z.number({ error: M.WholeYears }).int(M.WholeYears).min(0, M.WholeYears),
    experienceYearsMax: z.number({ error: M.WholeYears }).int(M.WholeYears).min(0, M.WholeYears),
    salaryMin: optionalAmount,
    salaryMax: optionalAmount,
    openings: z.number({ error: M.AtLeastOneOpening }).int().min(1, M.AtLeastOneOpening).max(500),
    closingDate: z.string().optional(),
    description: z.string().trim().min(1, M.DescribeRole).max(4000),
    requirements: z.string().trim().min(1, M.ListRequirements).max(4000),
  })
  .refine((v) => v.experienceYearsMax >= v.experienceYearsMin, { path: ['experienceYearsMax'], message: M.MaxExperienceBelowMin })
  .refine((v) => v.salaryMax == null || v.salaryMax >= (v.salaryMin ?? 0), { path: ['salaryMax'], message: M.MaxSalaryBelowMin });
export type JobForm = z.infer<typeof jobSchema>;

export const candidateSchema = z.object({
  firstName: z.string().trim().min(1, M.Required).max(100),
  lastName: z.string().trim().min(1, M.Required).max(100),
  email: z.email(M.EnterValidEmail).max(255),
  phone: z.string().trim().max(50).regex(/^[0-9+\-\s()]*$/, M.DigitsSpacesAndOnly).optional(),
  source: optionalText(100),
  resumeUrl: z.string().trim().max(500).regex(/^(https?:\/\/\S+)?$/i, M.WebLinkOnly).optional(),
});
export type CandidateForm = z.infer<typeof candidateSchema>;

export const reasonSchema = (required: boolean) => z.object({
  reason: z.string().trim().max(500).refine((v) => !required || v.length > 0, M.GiveReason),
});
export type ReasonForm = z.infer<ReturnType<typeof reasonSchema>>;

export const noteSchema = z.object({ body: z.string().trim().min(1, M.WriteSomething).max(2000) });
export type NoteForm = z.infer<typeof noteSchema>;

export const interviewSchema = z.object({
  interviewerEmployeeId: id(M.ChooseInterviewer),
  scheduledAt: z.string().regex(/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/, M.ChooseTime),
  locationOrLink: z.string().trim().min(1, M.EnterLocationOrLink).max(500),
});
export type InterviewForm = z.infer<typeof interviewSchema>;

export const feedbackSchema = z.object({
  result: id(M.ChooseResult).max(3, M.ChooseResult),
  rating: z.number({ error: M.ChooseRating }).int().min(1, M.ChooseRating).max(5, M.ChooseRating),
  feedback: z.string().trim().min(1, M.WriteFeedback).max(2000),
});
export type FeedbackForm = z.infer<typeof feedbackSchema>;

export const offerSchema = z.object({
  designationId: uuidRef(M.ChooseDesignation),
  offeredSalary: z.number({ error: M.EnterSalary }).positive(M.EnterSalary),
  joiningDate: date(M.ChooseJoiningDate),
  notes: optionalText(2000),
});
export type OfferForm = z.infer<typeof offerSchema>;

export const hireSchema = z.object({
  branchId: uuidRef(M.ChooseBranch),
  managerId: z.number().int().positive().nullable(),
  employmentType: z.number().int().min(0).max(4),
  nationalId: z.string().trim().min(4, M.EnterNationalId).max(50),
  dateOfBirth: date(M.EnterDateOfBirth),
  gender: id(M.ChooseGender),
  maritalStatus: id(M.ChooseMaritalStatus),
  address: optionalText(500),
});
export type HireForm = z.infer<typeof hireSchema>;

export const declineSchema = z.object({ reason: optionalText(500) });
export type DeclineForm = z.infer<typeof declineSchema>;
