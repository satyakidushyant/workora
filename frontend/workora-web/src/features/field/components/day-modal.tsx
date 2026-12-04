'use client';

import { Modal } from '@workora/shared/components/ui/modal';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { useFieldDay } from '../hooks/useField';
import { FieldMessages as Msg } from '../messages';
import { DaySummary } from './day-summary';
import { RouteSketch } from './route-sketch';
import { VisitList } from './visit-list';

/** One person's field day for the team view. */
export function DayModal({ person, date, onOpenChange }: { person: { id: number; name: string } | null; date: string; onOpenChange: (v: boolean) => void }) {
  const { data, error, isLoading, mutate } = useFieldDay(person?.id ?? null, date);
  const now = new Date();
  return (
    <Modal open={!!person} onOpenChange={onOpenChange} title={person?.name ?? ''} wide>
      {error ? <ErrorState message={error.message} onRetry={() => mutate()} />
        : isLoading || !data ? <Skeleton className="h-64 w-full" />
        : (
          <div className="space-y-4">
            <DaySummary day={data} now={now} />
            <section aria-label={Msg.Route}><RouteSketch points={data.points} /></section>
            <section aria-label={Msg.Visits}><VisitList visits={data.visits} now={now} /></section>
          </div>
        )}
    </Modal>
  );
}
