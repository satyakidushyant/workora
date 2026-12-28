'use client';

import { ArrowLeft, ExternalLink } from 'lucide-react';
import Link from 'next/link';
import { use } from 'react';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { StageBadge } from '@/features/recruitment/components/badges';
import { CandidateActionButtons } from '@/features/recruitment/components/candidate-actions';
import { CandidateTimeline } from '@/features/recruitment/components/candidate-timeline';
import { InterviewList } from '@/features/recruitment/components/interviews';
import { OfferList } from '@/features/recruitment/components/offers';
import { useCandidate } from '@/features/recruitment/hooks/useRecruitment';

/** One candidate. Open to the hiring team, and to interviewers for their own rounds (the server trims what they see). */
function CandidatePage({ id }: { id: string }) {
  const { data, error, isLoading, mutate } = useCandidate(id);
  const seesPipeline = useHasPermission(Permissions.RecruitmentView);
  const seesOffers = useHasPermission(Permissions.RecruitmentOffer);

  const back = data && seesPipeline
    ? <Link href={`/app/recruitment/jobs/${data.candidate.jobPostingId}`} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> {data.candidate.jobTitle}</Link>
    : <Link href={seesPipeline ? '/app/recruitment' : '/app/my/interviews'} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> {seesPipeline ? 'Recruitment' : 'My interviews'}</Link>;
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{back}<Skeleton className="h-40" /></>;

  const c = data.candidate;

  return (
    <>
      {back}
      <PageHeader title={c.fullName}
        description={<span className="flex flex-wrap items-center gap-2"><span className="text-sm text-slate-500">{c.jobTitle}</span><StageBadge stage={c.stage} /></span>}
        actions={<CandidateActionButtons detail={data} />} />
      {c.rejectionReason && (c.stage === 6 || c.stage === 7) && (
        <p className="-mt-2 mb-4 text-sm text-slate-500">{c.stage === 6 ? 'Rejected' : 'Withdrew'}: {c.rejectionReason}</p>
      )}
      {c.stage === 5 && c.employeeId && (
        <p className="-mt-2 mb-4 text-sm text-slate-500">Hired {c.hiredAt ? formatDate(c.hiredAt) : ''}. <Link href={`/app/employees/${c.employeeId}`} className="text-brand-600 hover:underline">Open their employee record</Link></p>
      )}

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          <Card>
            <CardHeader title="Interviews" />
            <CardBody><InterviewList interviews={data.interviews} candidateId={c.id} candidateName={c.fullName} /></CardBody>
          </Card>
          {seesOffers && (
            <Card>
              <CardHeader title="Offer" />
              <CardBody><OfferList offers={data.offers} candidateId={c.id} /></CardBody>
            </Card>
          )}
          {seesPipeline && (
            <Card>
              <CardHeader title="Notes and activity" />
              <CardBody><CandidateTimeline candidateId={c.id} notes={data.notes} canNote={c.actions.note} /></CardBody>
            </Card>
          )}
        </div>
        <Card className="self-start">
          <CardHeader title="Details" />
          <CardBody>
            <DefinitionList items={[
              { label: 'Email', value: <a href={`mailto:${c.email}`} className="text-brand-600 hover:underline">{c.email}</a> },
              { label: 'Phone', value: c.phone ?? '—' },
              { label: 'Came from', value: c.source ?? '—' },
              { label: 'Resume', value: c.resumeUrl
                ? <a href={c.resumeUrl} target="_blank" rel="noopener noreferrer" className="inline-flex items-center gap-1 text-brand-600 hover:underline">Open <ExternalLink className="h-3 w-3" aria-hidden /></a>
                : '—' },
              { label: 'Applied', value: formatDate(c.appliedAt) },
            ]} />
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const seesPipeline = useHasPermission(Permissions.RecruitmentView);
  if (!isUuid(id)) return <LinkOutOfDate listHref={seesPipeline ? '/app/recruitment' : '/app/my/interviews'} listLabel={seesPipeline ? 'Recruitment' : 'My interviews'} />;
  return <CandidatePage id={id} />;
}
