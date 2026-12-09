import { z } from 'zod';
import { CompanySetupMessages } from '@/features/company-setup/messages';

const code = z.string().trim().min(1, CompanySetupMessages.Required).max(50).regex(/^[A-Za-z0-9_-]+$/, CompanySetupMessages.LettersDigitsAndOnly);
const optionalId = z.number().int().positive().nullable();

export const departmentSchema = z.object({
  code,
  name: z.string().trim().min(1, CompanySetupMessages.Required).max(200),
  parentDepartmentId: optionalId,
});
export type DepartmentForm = z.infer<typeof departmentSchema>;

export const designationSchema = z.object({
  departmentId: z.number({ error: CompanySetupMessages.ChooseDepartment }).int().positive(CompanySetupMessages.ChooseDepartment),
  title: z.string().trim().min(1, CompanySetupMessages.Required).max(200),
  level: z.number({ error: CompanySetupMessages.EnterLevel }).int(CompanySetupMessages.WholeNumber).min(1, CompanySetupMessages.AtLeast1).max(99),
  grade: z.string().trim().max(20).optional(),
  description: z.string().trim().max(500).optional(),
});
export type DesignationForm = z.infer<typeof designationSchema>;

export const branchSchema = z.object({
  name: z.string().trim().min(1, CompanySetupMessages.Required).max(200),
  code,
  location: z.string().trim().min(1, CompanySetupMessages.Required).max(200),
  address: z.string().trim().max(500).optional(),
  timezone: z.string().min(1, CompanySetupMessages.ChooseTimeZone),
  isHeadOffice: z.boolean(),
  state: z.string().optional(),
  latitude: z.string().trim().optional(),
  longitude: z.string().trim().optional(),
  geofenceRadiusMeters: z.string().trim().optional(),
}).superRefine((v, ctx) => {
  const lat = v.latitude ? Number(v.latitude) : null;
  const lon = v.longitude ? Number(v.longitude) : null;
  if (lat != null && (!Number.isFinite(lat) || lat < -90 || lat > 90)) ctx.addIssue({ code: 'custom', path: ['latitude'], message: CompanySetupMessages.LatitudeRange });
  if (lon != null && (!Number.isFinite(lon) || lon < -180 || lon > 180)) ctx.addIssue({ code: 'custom', path: ['longitude'], message: CompanySetupMessages.LongitudeRange });
  if ((lat == null) !== (lon == null)) ctx.addIssue({ code: 'custom', path: [lat == null ? 'latitude' : 'longitude'], message: CompanySetupMessages.BothCoordinates });
  if (v.geofenceRadiusMeters) {
    const r = Number(v.geofenceRadiusMeters);
    if (!Number.isInteger(r) || r < 25 || r > 5000) ctx.addIssue({ code: 'custom', path: ['geofenceRadiusMeters'], message: CompanySetupMessages.RadiusRange });
    else if (lat == null) ctx.addIssue({ code: 'custom', path: ['geofenceRadiusMeters'], message: CompanySetupMessages.RadiusNeedsPlace });
  }
});
export type BranchForm = z.infer<typeof branchSchema>;
