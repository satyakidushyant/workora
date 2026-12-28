import { describe, expect, it } from 'vitest';
import { candidateSchema, feedbackSchema, hireSchema, interviewSchema, jobSchema, offerSchema, reasonSchema } from './recruitment.schema';

describe('recruitment schemas', () => {
  const job = {
    title: 'Backend developer', departmentId: '00000000-0000-0000-0000-000000000002', employmentType: 1, location: 'Pune', experienceYearsMin: 2, experienceYearsMax: 5,
    salaryMin: 800000, salaryMax: 1400000, openings: 2, closingDate: '', description: 'Build APIs', requirements: '.NET, SQL',
  };

  it('checks job postings', () => {
    expect(jobSchema.safeParse(job).success).toBe(true);
    expect(jobSchema.safeParse({ ...job, salaryMin: null, salaryMax: null }).success).toBe(true);
    expect(jobSchema.safeParse({ ...job, departmentId: '' }).success).toBe(false);
    expect(jobSchema.safeParse({ ...job, departmentId: 2 }).success).toBe(false);
    expect(jobSchema.safeParse({ ...job, experienceYearsMax: 1 }).success).toBe(false);
    expect(jobSchema.safeParse({ ...job, salaryMax: 100 }).success).toBe(false);
    expect(jobSchema.safeParse({ ...job, openings: 0 }).success).toBe(false);
  });

  it('accepts only web links for resumes', () => {
    const c = { firstName: 'Asha', lastName: 'Rao', email: 'asha@example.com', phone: '', source: '', resumeUrl: '' };
    expect(candidateSchema.safeParse(c).success).toBe(true);
    expect(candidateSchema.safeParse({ ...c, resumeUrl: 'https://cv.example.com/a' }).success).toBe(true);
    expect(candidateSchema.safeParse({ ...c, resumeUrl: 'javascript:alert(1)' }).success).toBe(false);
    expect(candidateSchema.safeParse({ ...c, email: 'nope' }).success).toBe(false);
  });

  it('needs a reason only when rejecting', () => {
    expect(reasonSchema(true).safeParse({ reason: ' ' }).success).toBe(false);
    expect(reasonSchema(false).safeParse({ reason: '' }).success).toBe(true);
  });

  it('checks interviews, feedback, offers and hiring', () => {
    expect(interviewSchema.safeParse({ interviewerEmployeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', scheduledAt: '2026-12-08T10:30', locationOrLink: 'Room 2' }).success).toBe(true);
    expect(interviewSchema.safeParse({ interviewerEmployeeId: '4b3dc240-2f7f-4788-8f5c-1805306d17f3', scheduledAt: '', locationOrLink: 'Room 2' }).success).toBe(false);
    expect(feedbackSchema.safeParse({ result: 1, rating: 4, feedback: 'Strong on SQL' }).success).toBe(true);
    expect(feedbackSchema.safeParse({ result: 1, rating: 0, feedback: 'x' }).success).toBe(false);
    expect(offerSchema.safeParse({ designationId: '00000000-0000-0000-0000-000000000009', offeredSalary: 1200000, joiningDate: '2027-01-04' }).success).toBe(true);
    expect(offerSchema.safeParse({ designationId: '00000000-0000-0000-0000-000000000009', offeredSalary: 0, joiningDate: '2027-01-04' }).success).toBe(false);
    const hire = { branchId: '00000000-0000-0000-0000-000000000001', managerId: null, employmentType: 0, nationalId: 'ABCD1234', dateOfBirth: '1995-04-01', gender: 2, maritalStatus: 1 };
    expect(hireSchema.safeParse(hire).success).toBe(true);
    expect(hireSchema.safeParse({ ...hire, branchId: '' }).success).toBe(false);
  });
});
