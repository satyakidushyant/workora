import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { CandidateStageCode, InterviewResultCode, Job, JobStatusCode, OfferStatusCode } from './types';

export function jobTone(status: JobStatusCode): BadgeTone {
  return status === 2 ? 'success' : status === 4 ? 'warning' : 'neutral';
}

export function stageTone(stage: CandidateStageCode): BadgeTone {
  return stage === 5 ? 'success' : stage === 4 ? 'info' : stage === 6 ? 'danger' : stage === 7 ? 'neutral' : stage === 3 ? 'info' : 'warning';
}

export function offerTone(status: OfferStatusCode): BadgeTone {
  return status === 3 ? 'success' : status === 2 ? 'info' : status === 4 || status === 6 ? 'danger' : 'neutral';
}

export function resultTone(result: InterviewResultCode): BadgeTone {
  return result === 1 ? 'success' : result === 2 ? 'danger' : 'warning';
}

/** The stages of the board, in order; the closed ones are folded together at the end. */
export const BOARD_STAGES: CandidateStageCode[] = [1, 2, 3, 4, 5];

/** Still in the running (not hired, rejected or withdrawn). */
export const isActiveStage = (stage: CandidateStageCode) => stage <= 4;

const lakh = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 0 });

/** "8,00,000 – 14,00,000", "Up to 5,00,000", "From 3,00,000" or "Not stated". */
export function salaryRange(min: number | null, max: number | null): string {
  if (min == null && max == null) return 'Not stated';
  if (min == null || min === 0) return max == null ? 'Not stated' : `Up to ${lakh.format(max)}`;
  if (max == null) return `From ${lakh.format(min)}`;
  return min === max ? lakh.format(min) : `${lakh.format(min)} – ${lakh.format(max)}`;
}

/** "Fresher", "2+ years", "2–5 years". */
export function experience(job: Pick<Job, 'experienceYearsMin' | 'experienceYearsMax'>): string {
  const { experienceYearsMin: min, experienceYearsMax: max } = job;
  if (max === 0) return 'Fresher';
  if (min === max) return `${min} ${min === 1 ? 'year' : 'years'}`;
  return `${min}–${max} years`;
}

/** An amount in the offer's currency, no decimals: "₹12,00,000". */
export function money(amount: number, currency = 'INR'): string {
  try {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency, maximumFractionDigits: 0 }).format(amount);
  } catch {
    return `${currency} ${lakh.format(amount)}`;
  }
}

/** "Tue 08 Dec, 10:30" in the viewer's time zone. */
export function when(iso: string): string {
  return new Date(iso).toLocaleString('en-GB', { weekday: 'short', day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit' });
}

/** An ISO time as the value of a datetime-local input, in the viewer's time zone. */
export function toLocalInput(iso: string): string {
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/** A datetime-local value (the viewer's time zone) as an ISO time with offset, for the API. */
export function fromLocalInput(value: string): string {
  return new Date(value).toISOString();
}

/** "Link expires in 3 days", "… today", "… tomorrow" or "Link expired", counted in calendar days of the viewer. */
export function linkExpiry(iso: string | null, now: number = Date.now()): string | null {
  if (!iso) return null;
  const end = Date.parse(iso);
  if (end <= now) return 'Link expired';
  const day = (t: number) => { const d = new Date(t); return Date.UTC(d.getFullYear(), d.getMonth(), d.getDate()); };
  const days = Math.round((day(end) - day(now)) / 86_400_000);
  return days === 0 ? 'Link expires today' : days === 1 ? 'Link expires tomorrow' : `Link expires in ${days} days`;
}
