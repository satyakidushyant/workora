import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { TrainingEnrollmentStatusCode, TrainingProgram, TrainingProgramStatusCode } from './types';

export function programTone(status: TrainingProgramStatusCode): BadgeTone {
  return status === 2 ? 'info' : status === 3 ? 'success' : status === 4 ? 'danger' : 'neutral';
}

export function enrollmentTone(status: TrainingEnrollmentStatusCode): BadgeTone {
  return status === 1 ? 'info' : status === 2 ? 'success' : status === 3 ? 'warning' : 'neutral';
}

const day = (iso: string) => Date.UTC(Number(iso.slice(0, 4)), Number(iso.slice(5, 7)) - 1, Number(iso.slice(8, 10)));
const daysBetween = (from: string, to: string) => Math.round((day(to) - day(from)) / 86_400_000);

/** Length of a program: "1 day", "3 days". Dates are yyyy-mm-dd. */
export function durationLabel(startDate: string, endDate: string): string {
  const n = daysBetween(startDate, endDate) + 1;
  return n === 1 ? '1 day' : `${n} days`;
}

/** Where an open program stands: "Starts today", "Starts tomorrow", "Starts in 5 days", "Running", "Ended". */
export function whenLabel(p: Pick<TrainingProgram, 'startDate' | 'endDate'>, today: string): string {
  const toStart = daysBetween(today, p.startDate);
  if (toStart > 1) return `Starts in ${toStart} days`;
  if (toStart === 1) return 'Starts tomorrow';
  if (toStart === 0) return 'Starts today';
  return daysBetween(today, p.endDate) >= 0 ? 'Running' : 'Ended';
}

/** "4 enrolled" without a limit, "4 of 20 seats" with one. */
export function seatsLabel(p: Pick<TrainingProgram, 'enrolled' | 'capacity'>): string {
  return p.capacity == null ? `${p.enrolled} enrolled` : `${p.enrolled} of ${p.capacity} seats`;
}

/** "4.5 of 5 from 2 ratings", or null when nobody has rated it. */
export function ratingLabel(p: Pick<TrainingProgram, 'averageRating' | 'feedbackCount'>): string | null {
  if (p.averageRating == null || p.feedbackCount === 0) return null;
  const avg = Number.isInteger(p.averageRating) ? String(p.averageRating) : p.averageRating.toFixed(1);
  return `${avg} of 5 from ${p.feedbackCount} ${p.feedbackCount === 1 ? 'rating' : 'ratings'}`;
}

/** Days from a to b (yyyy-mm-dd), inclusive of both; for the form's length check. */
export function spanDays(startDate: string, endDate: string): number {
  return daysBetween(startDate, endDate) + 1;
}
