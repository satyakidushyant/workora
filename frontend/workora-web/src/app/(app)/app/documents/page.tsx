'use client';

import { Upload } from 'lucide-react';
import Link from 'next/link';
import { useSearchParams } from 'next/navigation';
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
import { DocumentStatusBadge, ExpiryText } from '@/features/documents/components/badges';
import { DocumentActions } from '@/features/documents/components/document-actions';
import { DocumentFileLink } from '@/features/documents/components/document-file-link';
import { DocumentModal } from '@/features/documents/components/document-modal';
import { expiryFromQuery } from '@/features/documents/format';
import { useDocuments } from '@/features/documents/hooks/useDocuments';
import {
  DocumentCategory, DocumentStatus, type DocumentCategoryCode, type DocumentExpiryCode, type DocumentRecord, type DocumentStatusCode,
} from '@/features/documents/types';

const PAGE_SIZE = 20;

function Documents() {
  const canManage = useHasPermission(Permissions.DocumentsManage);
  const [status, setStatus] = useState('');
  // A reminder links here with ?expiry=1 (expiring in 30 days).
  const [expiry, setExpiry] = useState<string>(expiryFromQuery(useSearchParams().get('expiry')));
  const [whose, setWhose] = useState('');
  const [category, setCategory] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [uploading, setUploading] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useDocuments({
    pageNumber: page, pageSize: PAGE_SIZE,
    status: status ? (Number(status) as DocumentStatusCode) : undefined,
    expiry: expiry ? (Number(expiry) as DocumentExpiryCode) : undefined,
    companyOnly: whose === 'company' || undefined,
    category: category ? (Number(category) as DocumentCategoryCode) : undefined,
    searchTerm: searchTerm || undefined,
  });
  const counts = data?.counts;
  const tiles = [
    { label: 'Waiting for a check', value: counts?.toVerify, status: '1', expiry: '' },
    { label: 'Expiring in 30 days', value: counts?.expiringSoon, status: '', expiry: '1' },
    { label: 'Expired', value: counts?.expired, status: '', expiry: '2' },
    { label: 'All documents', value: counts?.total, status: '', expiry: '' },
  ];
  const filter = (next: { status?: string; expiry?: string }) => {
    if (next.status !== undefined) setStatus(next.status);
    if (next.expiry !== undefined) setExpiry(next.expiry);
    setPage(1);
  };

  const columns: Column<DocumentRecord>[] = [
    { key: 'title', header: 'Document', cell: (d) => (
      <span className="block min-w-0"><DocumentFileLink document={d} />
        <span className="block text-xs text-slate-500">{DocumentCategory[d.category]}</span></span>
    ) },
    ...(canManage ? [{ key: 'whose', header: 'Whose', cell: (d: DocumentRecord) => (d.employeeId == null
      ? <span className="text-sm">Company<span className="block text-xs text-slate-500">{d.isShared ? 'Every employee can see it' : 'HR only'}</span></span>
      : <span className="text-sm"><Link href={`/app/employees/${d.employeeId}`} className="text-brand-600 hover:underline">{d.employeeName}</Link>
        {d.employeeCode && <span className="block text-xs text-slate-500">{d.employeeCode}</span>}</span>) }] : []),
    { key: 'expiry', header: 'Valid till', cell: (d) => (d.expiryDate
      ? <span className="whitespace-nowrap text-sm">{formatDate(d.expiryDate)}<ExpiryText daysToExpiry={d.daysToExpiry} className="block text-xs" /></span>
      : <span className="text-sm text-slate-400">No expiry</span>) },
    ...(canManage ? [
      { key: 'status', header: 'Status', cell: (d: DocumentRecord) => <DocumentStatusBadge status={d.status} /> },
      { key: 'actions', header: '', cell: (d: DocumentRecord) => <DocumentActions document={d} /> },
    ] : []),
  ];

  return (
    <>
      <PageHeader title={canManage ? 'Documents' : 'Company documents'}
        description={canManage ? 'Employees’ documents and the company’s own: check what people hand in and renew what expires.' : 'Policies, forms and lists your company shares with everyone.'}
        actions={canManage && <Button onClick={() => setUploading(true)}><Upload className="h-4 w-4" aria-hidden /> Upload</Button>} />
      <CompanyNote />
      {canManage && (
        <div className="mb-6 grid grid-cols-2 gap-3 lg:grid-cols-4">
          {tiles.map((t) => {
            const active = status === t.status && expiry === t.expiry;
            return (
              <button key={t.label} type="button" aria-pressed={active} onClick={() => filter({ status: t.status, expiry: t.expiry })}
                className={cn('rounded-lg border bg-white p-4 text-left transition-colors dark:bg-slate-900',
                  active ? 'border-brand-500 ring-1 ring-brand-500' : 'border-slate-200 hover:border-slate-300 dark:border-slate-800')}>
                <span className="block text-sm text-slate-500">{t.label}</span>
                <span className="mt-1 block text-2xl font-semibold tabular-nums text-slate-900 dark:text-slate-100">{t.value ?? '—'}</span>
              </button>
            );
          })}
        </div>
      )}
      <Card>
        <div className="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          {canManage && (
            <>
              <Field label="Whose" htmlFor="doc-whose">
                <Select id="doc-whose" className="w-44" value={whose} onChange={(e) => { setWhose(e.target.value); setPage(1); }}>
                  <option value="">Everyone’s</option>
                  <option value="company">The company’s</option>
                </Select>
              </Field>
              <Field label="Status" htmlFor="doc-status">
                <Select id="doc-status" className="w-44" value={status} onChange={(e) => filter({ status: e.target.value })}>
                  <option value="">All</option>
                  {Object.entries(DocumentStatus).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
                </Select>
              </Field>
              <Field label="Expiry" htmlFor="doc-expiry">
                <Select id="doc-expiry" className="w-44" value={expiry} onChange={(e) => filter({ expiry: e.target.value })}>
                  <option value="">All</option>
                  <option value="1">In the next 30 days</option>
                  <option value="2">Expired</option>
                </Select>
              </Field>
            </>
          )}
          <Field label="What it is" htmlFor="doc-cat">
            <Select id="doc-cat" className="w-44" value={category} onChange={(e) => { setCategory(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {Object.entries(DocumentCategory).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
            </Select>
          </Field>
          <Field label="Search" htmlFor="doc-search">
            <Input id="doc-search" className="w-64" placeholder={canManage ? 'Title, file or employee' : 'Title or file'} value={search}
              onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </Field>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(d) => String(d.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          empty={<EmptyState title="No documents" description={canManage ? 'Nothing matches these filters.' : 'Your company has not shared any documents yet.'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      {canManage && <DocumentModal document={null} open={uploading} onOpenChange={setUploading} />}
    </>
  );
}

export default function Page() {
  return <RequirePermission permission={Permissions.DocumentsView}><Suspense><Documents /></Suspense></RequirePermission>;
}
