'use client';

import { ExternalLink, MessageSquareText } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { RequireModule, RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { ModuleCodes } from '@workora/shared/constants/modules';
import { Permissions } from '@workora/shared/constants/permissions';
import { NotLinked } from '@/features/my/components/not-linked';
import { useIsEmployee } from '@/features/my/hooks/useMy';
import { ResultBadge, Stars } from '@/features/recruitment/components/badges';
import { FeedbackModal, Where } from '@/features/recruitment/components/interviews';
import { when } from '@/features/recruitment/format';
import { useMyInterviews } from '@/features/recruitment/hooks/useRecruitment';
import type { MyInterview } from '@/features/recruitment/types';

function Row({ m, onFeedback }: { m: MyInterview; onFeedback?: () => void }) {
  const i = m.interview;
  return (
    <li className="flex flex-wrap items-start justify-between gap-3 py-3">
      <div className="text-sm">
        <p className="font-medium text-slate-900 dark:text-slate-100">
          <Link href={`/app/recruitment/candidates/${m.candidateId}`} className="hover:underline">{m.candidateName}</Link>
          <span className="font-normal text-slate-500"> · {m.jobTitle} · round {i.round}</span>
        </p>
        <p className="text-slate-500">{when(i.scheduledAt)} · <Where value={i.locationOrLink} />
          {m.resumeUrl && <> · <a href={m.resumeUrl} target="_blank" rel="noopener noreferrer" className="inline-flex items-center gap-1 text-brand-600 hover:underline">Resume <ExternalLink className="h-3 w-3" aria-hidden /></a></>}
        </p>
        {i.status === 2 && i.result && <p className="mt-1 flex items-center gap-2"><ResultBadge result={i.result} />{i.rating != null && <Stars rating={i.rating} />}</p>}
        {i.status === 3 && <p className="mt-1 text-xs text-slate-500">Cancelled</p>}
      </div>
      {onFeedback && <Button size="sm" onClick={onFeedback}><MessageSquareText className="h-4 w-4" aria-hidden /> Give feedback</Button>}
    </li>
  );
}

function MyInterviews() {
  const isEmployee = useIsEmployee();
  const { data, error, isLoading, mutate } = useMyInterviews();
  const [rating, setRating] = useState<MyInterview | null>(null);

  if (isEmployee === false) return <NotLinked />;
  const header = <PageHeader title="My interviews" description="Interview rounds you have been asked to take. Give your feedback once the interview is done." />;
  if (error) return <>{header}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{header}<Skeleton className="h-40" /></>;

  const now = Date.now();
  const waiting = data.filter((m) => m.interview.actions.feedback);
  const coming = waiting.filter((m) => Date.parse(m.interview.scheduledAt) > now);
  const owed = waiting.filter((m) => Date.parse(m.interview.scheduledAt) <= now);
  const past = data.filter((m) => !m.interview.actions.feedback);

  return (
    <>
      {header}
      {data.length === 0 && <EmptyState title="No interviews" description="When someone asks you to interview a candidate, the round shows up here." />}
      <div className="space-y-6">
        {owed.length > 0 && (
          <Card>
            <CardHeader title="Waiting for your feedback" description="The hiring team cannot move on until you give it." />
            <CardBody><ul className="divide-y divide-slate-100 dark:divide-slate-800">{owed.map((m) => <Row key={m.interview.id} m={m} onFeedback={() => setRating(m)} />)}</ul></CardBody>
          </Card>
        )}
        {coming.length > 0 && (
          <Card>
            <CardHeader title="Coming up" />
            <CardBody><ul className="divide-y divide-slate-100 dark:divide-slate-800">{coming.map((m) => <Row key={m.interview.id} m={m} onFeedback={() => setRating(m)} />)}</ul></CardBody>
          </Card>
        )}
        {past.length > 0 && (
          <Card>
            <CardHeader title="Done" />
            <CardBody><ul className="divide-y divide-slate-100 dark:divide-slate-800">{past.map((m) => <Row key={m.interview.id} m={m} />)}</ul></CardBody>
          </Card>
        )}
      </div>
      {rating && <FeedbackModal open onOpenChange={(v) => !v && setRating(null)} interview={rating.interview} candidateName={rating.candidateName} />}
    </>
  );
}

export default function Page() {
  return (
    <RequireModule module={ModuleCodes.Recruitment}>
      <RequirePermission permission={Permissions.RecruitmentInterview}><MyInterviews /></RequirePermission>
    </RequireModule>
  );
}
