'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { use } from 'react';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { todayIst } from '@/features/onboarding/format';
import { ProgramStatusBadge } from '@/features/training/components/badges';
import { EnrollmentList } from '@/features/training/components/enrollment-list';
import { ProgramActionButtons } from '@/features/training/components/program-actions';
import { durationLabel, ratingLabel, seatsLabel, whenLabel } from '@/features/training/format';
import { useTrainingProgram } from '@/features/training/hooks/useTraining';
import { TrainingCategory, TrainingEnrollmentStatus, TrainingMode } from '@/features/training/types';

function ProgramPage({ id }: { id: string }) {
  const { data, error, isLoading, mutate } = useTrainingProgram(id);
  const canManage = useHasPermission(Permissions.TrainingManage);
  const canViewEmployees = useHasPermission(Permissions.EmployeesView);

  const back = (
    <Link href={canManage ? '/app/training' : '/app/my/training'} className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
      <ArrowLeft className="h-4 w-4" /> {canManage ? 'Training' : 'My training'}
    </Link>
  );
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{back}<Skeleton className="h-40" /></>;

  const p = data.program;
  const today = todayIst();
  const rating = ratingLabel(p);
  const link = p.location && /^https?:\/\//i.test(p.location);

  return (
    <>
      {back}
      <PageHeader title={p.title}
        description={<span className="flex flex-wrap items-center gap-2"><span className="text-sm text-slate-500">{TrainingCategory[p.category]}</span><ProgramStatusBadge status={p.status} /></span>}
        actions={<ProgramActionButtons detail={data} canManage={canManage} />} />
      {p.status === 4 && <div className="mb-4"><Alert tone="warning" title="This program was cancelled">{p.cancelReason}</Alert></div>}
      {p.status === 1 && <div className="mb-4"><Alert tone="info" title="Draft">Only HR sees it. Announce it to let managers nominate and employees sign up.</Alert></div>}
      {data.mine && !canManage && (
        <div className="mb-4">
          <Alert tone="info" title={`You are ${data.mine.status === 1 ? 'enrolled' : TrainingEnrollmentStatus[data.mine.status].toLowerCase()}`}>
            {data.mine.nominatedByName ? `Nominated by ${data.mine.nominatedByName}.` : 'You signed up yourself.'}
          </Alert>
        </div>
      )}

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="People" description={seatsLabel(p) + (p.status === 2 && p.seatsLeft === 0 ? ' · Full' : '')} />
          <CardBody><EnrollmentList detail={data} linkProfiles={canViewEmployees} /></CardBody>
        </Card>
        <Card className="self-start">
          <CardHeader title="Details" />
          <CardBody className="space-y-4">
            {p.description && <p className="whitespace-pre-line text-sm text-slate-600 dark:text-slate-300">{p.description}</p>}
            <DefinitionList items={[
              { label: 'When', value: <>{formatDate(p.startDate)}{p.endDate !== p.startDate && <> – {formatDate(p.endDate)}</>} <span className="text-slate-500">({durationLabel(p.startDate, p.endDate)})</span></> },
              ...(p.status === 2 ? [{ label: 'Status', value: whenLabel(p, today) }] : []),
              { label: 'Held', value: TrainingMode[p.mode] },
              { label: 'Trainer', value: p.trainerName },
              ...(p.location ? [{ label: p.mode === 2 ? 'Link' : 'Where', value: link
                ? <a href={p.location} target="_blank" rel="noopener noreferrer" className="break-all text-brand-600 hover:underline">{p.location}</a>
                : p.location }] : []),
              { label: 'Seats', value: p.capacity == null ? 'No limit' : `${p.capacity} (${p.seatsLeft} left)` },
              { label: 'Sign-up', value: p.allowSelfEnrol ? 'Open to everyone until the first day' : 'By nomination only' },
              ...(p.status === 3 ? [{ label: 'Completed', value: `${p.completed} of ${p.enrolled}` }] : []),
              ...(rating ? [{ label: 'Rating', value: rating }] : []),
              ...(p.completedAt ? [{ label: 'Marked held', value: formatDate(p.completedAt) }] : []),
            ]} />
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const canManage = useHasPermission(Permissions.TrainingManage);
  if (!isUuid(id)) return <LinkOutOfDate listHref={canManage ? '/app/training' : '/app/my/training'} listLabel={canManage ? 'Training' : 'My training'} />;
  // No permission gate: employees open programs they are in or can sign up for; the server decides who may see it.
  return <ProgramPage id={id} />;
}
