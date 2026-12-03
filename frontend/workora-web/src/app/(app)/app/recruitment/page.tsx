'use client';

import { Plus } from 'lucide-react';
import { useRouter, useSearchParams } from 'next/navigation';
import { Suspense, useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { cn, formatDate } from '@workora/shared/lib/utils';
import { CompanyNote } from '@/features/company-setup/components/setup-layout';
import { EmploymentType } from '@/features/employees/types';
import { JobStatusBadge, OfferStatusBadge, StageBadge } from '@/features/recruitment/components/badges';
import { JobModal } from '@/features/recruitment/components/job-modal';
import { experience, linkExpiry, money, when } from '@/features/recruitment/format';
import { useCandidates, useJobs, useOffers } from '@/features/recruitment/hooks/useRecruitment';
import {
  CandidateStage, JobStatus, OfferStatus,
  type Candidate, type CandidateStageCode, type Job, type JobStatusCode, type Offer, type OfferStatusCode,
} from '@/features/recruitment/types';

const PAGE_SIZE = 20;
type Tab = 'jobs' | 'candidates' | 'offers';
const TAB_LABELS: Record<Tab, string> = { jobs: 'Job postings', candidates: 'Candidates', offers: 'Offers' };

function Recruitment() {
  const router = useRouter();
  const params = useSearchParams();
  const canCreate = useHasPermission(Permissions.RecruitmentCreate);
  const canOffer = useHasPermission(Permissions.RecruitmentOffer);
  const requested = params.get('tab') as Tab | null;
  const tab: Tab = requested === 'candidates' || (requested === 'offers' && canOffer) ? requested : 'jobs';
  const [creating, setCreating] = useState(false);
  const jobs = useJobs({ pageNumber: 1, pageSize: 1 });
  const counts = jobs.data?.counts;

  const go = (t: Tab) => router.replace(t === 'jobs' ? '/app/recruitment' : `/app/recruitment?tab=${t}`);
  const tiles: { label: string; value: number | undefined; to: Tab }[] = [
    { label: 'Open postings', value: counts?.openJobs, to: 'jobs' },
    { label: 'Candidates in the running', value: counts?.activeCandidates, to: 'candidates' },
    { label: 'Interviews coming up', value: counts?.upcomingInterviews, to: 'candidates' },
    ...(canOffer ? [{ label: 'Offers waiting for an answer', value: counts?.offersOut, to: 'offers' as Tab }] : []),
  ];

  return (
    <>
      <PageHeader title="Recruitment" description="Job postings, the candidates for them, interview rounds and offers."
        actions={canCreate && <Button onClick={() => setCreating(true)}><Plus className="h-4 w-4" aria-hidden /> New posting</Button>} />
      <CompanyNote />
      <div className={cn('mb-6 grid gap-3', canOffer ? 'grid-cols-2 lg:grid-cols-4' : 'grid-cols-3')}>
        {tiles.map((t) => (
          <button key={t.label} type="button" onClick={() => go(t.to)}
            className="rounded-lg border border-slate-200 bg-white p-4 text-left hover:border-slate-300 dark:border-slate-800 dark:bg-slate-900">
            <span className="block text-sm text-slate-500">{t.label}</span>
            <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{t.value ?? '—'}</span>
          </button>
        ))}
      </div>
      <div role="tablist" aria-label="Recruitment" className="mb-4 flex gap-1 border-b border-slate-200 dark:border-slate-800">
        {(['jobs', 'candidates', ...(canOffer ? ['offers'] : [])] as Tab[]).map((t) => (
          <button key={t} type="button" role="tab" aria-selected={tab === t} onClick={() => go(t)}
            className={cn('-mb-px border-b-2 px-3 py-2 text-sm font-medium',
              tab === t ? 'border-brand-600 text-brand-700 dark:text-brand-300' : 'border-transparent text-slate-500 hover:border-slate-300 hover:text-slate-700 dark:hover:text-slate-300')}>
            {TAB_LABELS[t]}
          </button>
        ))}
      </div>
      {tab === 'jobs' && <Jobs />}
      {tab === 'candidates' && <Candidates />}
      {tab === 'offers' && <Offers />}
      <JobModal open={creating} onOpenChange={setCreating} onSaved={(d) => router.push(`/app/recruitment/jobs/${d.job.id}`)} />
    </>
  );
}

function Jobs() {
  const router = useRouter();
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useJobs({
    pageNumber: page, pageSize: PAGE_SIZE, status: status ? (Number(status) as JobStatusCode) : undefined, searchTerm: searchTerm || undefined,
  });

  const columns: Column<Job>[] = [
    { key: 'title', header: 'Posting', cell: (j) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{j.title}</span>
        <span className="block text-xs text-slate-500">{j.departmentName} · {j.location} · {EmploymentType[j.employmentType]}</span></span>
    ) },
    { key: 'exp', header: 'Experience', cell: (j) => <span className="whitespace-nowrap">{experience(j)}</span> },
    { key: 'open', header: 'Openings', className: 'text-right', cell: (j) => <span className="tabular-nums">{j.counts.hired}/{j.openings} filled</span> },
    { key: 'pipe', header: 'In the running', className: 'text-right', cell: (j) => <span className="tabular-nums">{j.counts.active}</span> },
    { key: 'status', header: 'Status', cell: (j) => <JobStatusBadge status={j.status} /> },
  ];

  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label="Status" htmlFor="rj-status">
          <Select id="rj-status" className="w-40" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
            <option value="">All</option>
            {Object.entries(JobStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
          </Select>
        </Field>
        <Field label="Search" htmlFor="rj-search">
          <Input id="rj-search" className="w-64" placeholder="Title or location" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        </Field>
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(j) => String(j.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        onRowClick={(j) => router.push(`/app/recruitment/jobs/${j.id}`)}
        empty={<EmptyState title="No job postings" description={status || searchTerm ? 'Nothing matches these filters.' : 'Write the first posting to start adding candidates.'} />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}

function Candidates() {
  const router = useRouter();
  const [stage, setStage] = useState('active');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useCandidates({
    pageNumber: page, pageSize: PAGE_SIZE,
    stage: stage && stage !== 'active' ? (Number(stage) as CandidateStageCode) : undefined,
    activeOnly: stage === 'active' || undefined,
    searchTerm: searchTerm || undefined,
  });

  const columns: Column<Candidate>[] = [
    { key: 'name', header: 'Candidate', cell: (c) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{c.fullName}</span><span className="block text-xs text-slate-500">{c.email}</span></span>
    ) },
    { key: 'job', header: 'Posting', cell: (c) => c.jobTitle },
    { key: 'next', header: 'Next interview', cell: (c) => c.nextInterviewAt ? <span className="whitespace-nowrap">{when(c.nextInterviewAt)}</span> : <span className="text-slate-400">—</span> },
    { key: 'applied', header: 'Applied', cell: (c) => <span className="whitespace-nowrap text-slate-500">{formatDate(c.appliedAt)}</span> },
    { key: 'stage', header: 'Stage', cell: (c) => <StageBadge stage={c.stage} /> },
  ];

  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label="Stage" htmlFor="rc-stage">
          <Select id="rc-stage" className="w-48" value={stage} onChange={(e) => { setStage(e.target.value); setPage(1); }}>
            <option value="active">In the running</option>
            <option value="">All</option>
            {Object.entries(CandidateStage).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
          </Select>
        </Field>
        <Field label="Search" htmlFor="rc-search">
          <Input id="rc-search" className="w-64" placeholder="Name or email" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        </Field>
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(c) => String(c.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        onRowClick={(c) => router.push(`/app/recruitment/candidates/${c.id}`)}
        empty={<EmptyState title="No candidates" description="Add candidates from an open job posting." />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}

function Offers() {
  const router = useRouter();
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useOffers({
    pageNumber: page, pageSize: PAGE_SIZE, status: status ? (Number(status) as OfferStatusCode) : undefined, searchTerm: searchTerm || undefined,
  });

  const columns: Column<Offer>[] = [
    { key: 'who', header: 'Candidate', cell: (o) => (
      <span><span className="font-medium text-slate-900 dark:text-slate-100">{o.candidateName}</span><span className="block text-xs text-slate-500">{o.designationTitle ?? o.jobTitle}</span></span>
    ) },
    { key: 'pay', header: 'Yearly salary', className: 'text-right', cell: (o) => <span className="tabular-nums">{money(o.offeredSalary)}</span> },
    { key: 'join', header: 'Joining', cell: (o) => <span className="whitespace-nowrap">{formatDate(o.joiningDate)}</span> },
    { key: 'link', header: 'Link', cell: (o) => <span className="whitespace-nowrap text-slate-500">{o.status === 2 ? linkExpiry(o.linkExpiresAt) : '—'}</span> },
    { key: 'status', header: 'Status', cell: (o) => <OfferStatusBadge status={o.status} /> },
  ];

  return (
    <Card>
      <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
        <Field label="Status" htmlFor="ro-status">
          <Select id="ro-status" className="w-44" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}>
            <option value="">All</option>
            {Object.entries(OfferStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
          </Select>
        </Field>
        <Field label="Search" htmlFor="ro-search">
          <Input id="ro-search" className="w-64" placeholder="Candidate" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        </Field>
      </div>
      <DataTable columns={columns} rows={data?.items} rowKey={(o) => String(o.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
        onRowClick={(o) => router.push(`/app/recruitment/candidates/${o.candidateId}`)}
        empty={<EmptyState title="No offers" description="Offers are made from a candidate who has been interviewed." />} />
      {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
    </Card>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.RecruitmentView}><Suspense><Recruitment /></Suspense></RequirePermission>;
}
