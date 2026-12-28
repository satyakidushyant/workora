'use client';

import { ArrowLeft, Lock, Pause, Pencil, Play, RotateCcw, UserPlus } from 'lucide-react';
import Link from 'next/link';
import { use, useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, DefinitionList, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { isUuid } from '@workora/shared/lib/ids';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { EmploymentType } from '@/features/employees/types';
import { JobStatusBadge, StageBadge } from '@/features/recruitment/components/badges';
import { CandidateModal } from '@/features/recruitment/components/candidate-modal';
import { JobModal } from '@/features/recruitment/components/job-modal';
import { BOARD_STAGES, experience, salaryRange, when } from '@/features/recruitment/format';
import { useJob, useRefreshRecruitment } from '@/features/recruitment/hooks/useRecruitment';
import { RecruitmentMessages } from '@/features/recruitment/messages';
import { recruitmentService as svc } from '@/features/recruitment/services/recruitment.service';
import { CandidateStage, type Candidate, type Job, type JobMove } from '@/features/recruitment/types';

const moved: Record<JobMove, string> = {
  publish: RecruitmentMessages.JobPublished, hold: RecruitmentMessages.JobHeld, close: RecruitmentMessages.JobClosed, reopen: RecruitmentMessages.JobReopened,
};

function JobActions({ job }: { job: Job }) {
  const refresh = useRefreshRecruitment();
  const [busy, setBusy] = useState<JobMove | null>(null);
  const [dialog, setDialog] = useState<'edit' | 'add' | 'close' | null>(null);
  const a = job.actions;
  const close = (v: boolean) => !v && setDialog(null);

  const move = async (m: JobMove) => {
    setBusy(m);
    try {
      await svc.moveJob(job.id, m);
      toast.success(moved[m]);
      await refresh();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      if (m === 'close') throw e;
    } finally {
      setBusy(null);
    }
  };

  return (
    <div className="flex flex-wrap gap-2">
      {a.addCandidate && <Button onClick={() => setDialog('add')}><UserPlus className="h-4 w-4" aria-hidden /> Add candidate</Button>}
      {a.publish && <Button loading={busy === 'publish'} onClick={() => move('publish')}><Play className="h-4 w-4" aria-hidden /> {job.status === 4 ? 'Resume' : 'Open posting'}</Button>}
      {a.reopen && <Button loading={busy === 'reopen'} onClick={() => move('reopen')}><RotateCcw className="h-4 w-4" aria-hidden /> Reopen</Button>}
      {a.edit && <Button variant="secondary" onClick={() => setDialog('edit')}><Pencil className="h-4 w-4" aria-hidden /> Edit</Button>}
      {a.hold && <Button variant="secondary" loading={busy === 'hold'} onClick={() => move('hold')}><Pause className="h-4 w-4" aria-hidden /> Put on hold</Button>}
      {a.close && <Button variant="ghost" onClick={() => setDialog('close')}><Lock className="h-4 w-4" aria-hidden /> Close</Button>}

      <JobModal open={dialog === 'edit'} onOpenChange={close} job={job} />
      <CandidateModal open={dialog === 'add'} onOpenChange={close} jobId={job.id} />
      <ConfirmModal open={dialog === 'close'} onOpenChange={close} title="Close this posting?" confirmLabel="Close posting"
        description="No new candidates can be added. Candidates already in the running stay where they are, and you can reopen it later."
        onConfirm={() => move('close')} />
    </div>
  );
}

function CandidateCard({ c }: { c: Candidate }) {
  return (
    <Link href={`/app/recruitment/candidates/${c.id}`}
      className="block rounded-lg border border-slate-200 bg-white p-3 text-sm hover:border-brand-400 dark:border-slate-800 dark:bg-slate-900">
      <span className="block font-medium text-slate-900 dark:text-slate-100">{c.fullName}</span>
      <span className="block truncate text-xs text-slate-500">{c.source ?? c.email}</span>
      {c.nextInterviewAt && <span className="mt-1 block text-xs text-brand-700 dark:text-brand-300">Interview {when(c.nextInterviewAt)}</span>}
    </Link>
  );
}

function JobPage({ id }: { id: string }) {
  const { data, error, isLoading, mutate } = useJob(id);
  const back = (
    <Link href="/app/recruitment" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700">
      <ArrowLeft className="h-4 w-4" /> Recruitment
    </Link>
  );
  if (error) return <>{back}<ErrorState message={error.message} onRetry={() => mutate()} /></>;
  if (isLoading || !data) return <>{back}<Skeleton className="h-40" /></>;

  const j = data.job;
  const out = data.candidates.filter((c) => c.stage >= 6);

  return (
    <>
      {back}
      <PageHeader title={j.title}
        description={<span className="flex flex-wrap items-center gap-2"><span className="text-sm text-slate-500">{j.departmentName} · {j.location}</span><JobStatusBadge status={j.status} /></span>}
        actions={<JobActions job={j} />} />
      {j.status === 1 && <p className="-mt-2 mb-4 text-sm text-slate-500">This posting is a draft. Open it to start adding candidates.</p>}

      <div className="mb-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-5" aria-label="Candidates by stage">
        {BOARD_STAGES.map((s) => {
          const list = data.candidates.filter((c) => c.stage === s);
          return (
            <section key={s} className="rounded-lg bg-slate-50 p-2 dark:bg-slate-900/60">
              <h2 className="mb-2 flex items-center justify-between px-1 text-xs font-medium text-slate-600 dark:text-slate-300">
                {CandidateStage[s]} <span className="tabular-nums text-slate-400">{list.length}</span>
              </h2>
              <div className="space-y-2">
                {list.map((c) => <CandidateCard key={c.id} c={c} />)}
                {list.length === 0 && <p className="px-1 pb-2 text-xs text-slate-400">Nobody</p>}
              </div>
            </section>
          );
        })}
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader title="About the role" />
          <CardBody className="space-y-4 text-sm">
            <p className="whitespace-pre-line text-slate-800 dark:text-slate-200">{j.description}</p>
            <div>
              <h3 className="mb-1 text-xs font-medium text-slate-500">What it needs</h3>
              <p className="whitespace-pre-line text-slate-800 dark:text-slate-200">{j.requirements}</p>
            </div>
          </CardBody>
        </Card>
        <div className="space-y-6">
          <Card>
            <CardHeader title="Details" />
            <CardBody>
              <DefinitionList items={[
                { label: 'Employment', value: EmploymentType[j.employmentType] },
                { label: 'Experience', value: experience(j) },
                { label: 'Yearly pay', value: salaryRange(j.salaryMin, j.salaryMax) },
                { label: 'Openings', value: `${j.counts.hired} of ${j.openings} filled` },
                { label: 'Applications close', value: j.closingDate ? formatDate(j.closingDate) : 'No date' },
                { label: 'Created', value: formatDate(j.createdAt) },
              ]} />
            </CardBody>
          </Card>
          {out.length > 0 && (
            <Card>
              <CardHeader title="Not going ahead" />
              <CardBody>
                <ul className="space-y-2 text-sm">
                  {out.map((c) => (
                    <li key={c.id} className="flex items-center justify-between gap-2">
                      <Link href={`/app/recruitment/candidates/${c.id}`} className="text-slate-800 hover:underline dark:text-slate-200">{c.fullName}</Link>
                      <StageBadge stage={c.stage} />
                    </li>
                  ))}
                </ul>
              </CardBody>
            </Card>
          )}
        </div>
      </div>
    </>
  );
}

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  if (!isUuid(id)) return <LinkOutOfDate listHref="/app/recruitment" listLabel="Recruitment" />;
  return <RequirePermission permission={Permissions.RecruitmentView}><JobPage id={id} /></RequirePermission>;
}
