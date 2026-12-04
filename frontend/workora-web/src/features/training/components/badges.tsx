import { Star } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { cn } from '@workora/shared/lib/utils';
import { enrollmentTone, programTone } from '../format';
import { TrainingEnrollmentStatus, TrainingProgramStatus, type TrainingEnrollmentStatusCode, type TrainingProgramStatusCode } from '../types';

export function ProgramStatusBadge({ status }: { status: TrainingProgramStatusCode }) {
  return <Badge tone={programTone(status)}>{TrainingProgramStatus[status]}</Badge>;
}

export function EnrollmentStatusBadge({ status }: { status: TrainingEnrollmentStatusCode }) {
  return <Badge tone={enrollmentTone(status)}>{TrainingEnrollmentStatus[status]}</Badge>;
}

/** A 1–5 rating as stars, read-only. */
export function Stars({ rating, className }: { rating: number; className?: string }) {
  return (
    <span className={cn('inline-flex items-center gap-0.5', className)} role="img" aria-label={`${rating} of 5 stars`}>
      {[1, 2, 3, 4, 5].map((n) => (
        <Star key={n} aria-hidden className={cn('h-3.5 w-3.5', n <= rating ? 'fill-amber-400 text-amber-400' : 'text-slate-300 dark:text-slate-600')} />
      ))}
    </span>
  );
}
