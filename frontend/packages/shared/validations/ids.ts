import { z } from 'zod';

/**
 * A required reference by uuid. Employees, users, roles, documents and the company structure (companies, branches, departments, designations,
 * holidays, financial years, shifts), attendance, leave, rosters, overtime, devices, field visits, payroll, salary structures,
 * payheads, salary revisions, loans, expense claims, tax declarations, recruitment, onboarding,
 * exits, performance, training, tasks, helpdesk, assets and policies are known to the API by uuid only (FR-AC.17); an empty choice fails with `message`.
 */
export const uuidRef = (message: string) => z.guid({ error: message });

/** An optional reference by uuid: null when nothing is chosen. */
export const optionalUuidRef = z.guid().nullable();
