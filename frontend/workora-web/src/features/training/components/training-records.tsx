'use client';

import { Star } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { formatDate } from '@workora/shared/lib/utils';
import { durationLabel } from '../format';
import { TrainingCategory, type TrainingRecord } from '../types';
import { EnrollmentStatusBadge, ProgramStatusBadge, Stars } from './badges';
import { FeedbackModal } from './enrollment-modals';

/** Programs someone is or was in, latest first, with their outcome. */
export function TrainingRecords({ records }: { records: TrainingRecord[] }) {
  const [rating, setRating] = useState<TrainingRecord | null>(null);

  return (
    <>
      <ul className="divide-y divide-slate-200 dark:divide-slate-800">
        {records.map(({ program: p, enrollment: e }) => (
          <li key={e.id} className="flex flex-col gap-2 py-3 sm:flex-row sm:items-start sm:justify-between">
            <div className="min-w-0">
              <Link href={`/app/training/${p.id}`} className="text-sm font-medium text-slate-900 hover:underline dark:text-slate-100">{p.title}</Link>
              <p className="mt-0.5 text-xs text-slate-500">
                {formatDate(p.startDate)}{p.endDate !== p.startDate && <> – {formatDate(p.endDate)}</>} · {durationLabel(p.startDate, p.endDate)} · {TrainingCategory[p.category]}
                {e.score != null && <> · Score {e.score}/100</>}
              </p>
              {p.status === 4 && p.cancelReason && <p className="mt-0.5 text-xs text-slate-500">Cancelled: {p.cancelReason}</p>}
              {e.rating != null && <Stars rating={e.rating} className="mt-1" />}
            </div>
            <div className="flex shrink-0 flex-wrap items-center gap-2">
              {p.status === 4 || p.status === 1 ? <ProgramStatusBadge status={p.status} /> : <EnrollmentStatusBadge status={e.status} />}
              {e.actions.giveFeedback && (
                <Button size="sm" variant="secondary" onClick={() => setRating({ program: p, enrollment: e })}><Star className="h-4 w-4" aria-hidden /> Rate it</Button>
              )}
            </div>
          </li>
        ))}
      </ul>
      <FeedbackModal enrollment={rating?.enrollment ?? null} programTitle={rating?.program.title ?? ''} open={rating !== null} onOpenChange={(v) => !v && setRating(null)} />
    </>
  );
}
