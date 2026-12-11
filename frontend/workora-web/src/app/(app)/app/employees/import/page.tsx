'use client';

import { ArrowLeft, Download, FileSpreadsheet, Upload } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useRef, useState } from 'react';
import { RequirePermission } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { Alert, EmptyState } from '@workora/shared/components/ui/feedback';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { Permissions } from '@workora/shared/constants/permissions';
import { ApiError } from '@workora/shared/lib/api-error';
import { clearDataCache } from '@workora/shared/lib/navigation';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { checkImportFile, IMPORT_ACCEPT, importSummary, visibleImportRows } from '@/features/employees/import/format';
import { employeeImportService as svc } from '@/features/employees/import/import.service';
import type { EmployeeImportPreview, EmployeeImportRow } from '@/features/employees/import/types';

const columns: Column<EmployeeImportRow>[] = [
  { key: 'row', header: 'Row', className: 'w-14 tabular-nums', cell: (r) => r.row },
  {
    key: 'name',
    header: 'Employee',
    cell: (r) => (
      <div className="min-w-0">
        <p className="truncate font-medium text-slate-900 dark:text-slate-100">{r.name || '—'}</p>
        <p className="truncate text-xs text-slate-500">{r.email || '—'}</p>
      </div>
    ),
  },
  { key: 'role', header: 'Department · Designation', cell: (r) => [r.department, r.designation].filter(Boolean).join(' · ') || '—' },
  { key: 'branch', header: 'Branch', cell: (r) => r.branch ?? '—' },
  { key: 'joined', header: 'Joining', cell: (r) => (r.joiningDate ? formatDate(r.joiningDate) : '—') },
  {
    key: 'problems',
    header: 'Check',
    cell: (r) => r.problems.length === 0
      ? <Badge tone="success">Ready</Badge>
      : (
        <ul className="space-y-0.5 text-xs text-red-700 dark:text-red-300">
          {r.problems.map((p) => <li key={`${p.field}-${p.message}`}><span className="font-medium">{p.field}:</span> {p.message}</li>)}
        </ul>
      ),
  },
];

function ImportEmployees() {
  const router = useRouter();
  const input = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const [preview, setPreview] = useState<EmployeeImportPreview | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [checking, setChecking] = useState(false);
  const [importing, setImporting] = useState(false);
  const [downloading, setDownloading] = useState(false);
  const [onlyProblems, setOnlyProblems] = useState(false);

  const download = async () => {
    setDownloading(true);
    try {
      await svc.template();
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setDownloading(false);
    }
  };

  const choose = async (chosen: File | undefined) => {
    if (input.current) input.current.value = '';
    if (!chosen) return;
    setFile(chosen);
    setPreview(null);
    setOnlyProblems(false);
    const reason = checkImportFile(chosen);
    setError(reason);
    if (reason) return;
    setChecking(true);
    try {
      const p = await svc.preview(chosen);
      setPreview(p);
      setOnlyProblems(p.withProblems > 0);
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setChecking(false);
    }
  };

  const run = async () => {
    if (!file || !preview?.canImport) return;
    setImporting(true);
    setError(null);
    try {
      const result = await svc.run(file);
      clearDataCache();
      toast.success(`${result.imported} ${result.imported === 1 ? 'employee' : 'employees'} imported.`);
      router.push('/app/employees');
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setImporting(false);
    }
  };

  const rows = preview ? visibleImportRows(preview.rows, onlyProblems) : [];
  return (
    <>
      <PageHeader
        title="Import employees"
        description="Add many employees to the active company from an Excel or CSV file."
        actions={<Button variant="secondary" asChild><Link href="/app/employees"><ArrowLeft className="h-4 w-4" /> Employees</Link></Button>}
      />
      <div className="space-y-6">
        <Card>
          <CardHeader title="1. Fill in the template" description="It lists this company's branches, departments and designations, and what each column takes." />
          <CardBody className="space-y-3 text-sm text-slate-600 dark:text-slate-400">
            <ul className="list-disc space-y-1 pl-5">
              <li>One employee per row, up to 1,000 at a time. Write dates as 2026-04-01 or 01/04/2026 (day first).</li>
              <li>Branch, department and designation must match names already set up in this company.</li>
              <li>Nothing is saved until every row is correct; the check below shows what to fix.</li>
            </ul>
            <Button variant="secondary" onClick={download} disabled={downloading}><Download className="h-4 w-4" /> {downloading ? 'Preparing…' : 'Download template'}</Button>
          </CardBody>
        </Card>

        <Card>
          <CardHeader title="2. Upload and check" description="Excel (.xlsx) or CSV (.csv), up to 2 MB." />
          <CardBody className="space-y-4">
            <input ref={input} type="file" accept={IMPORT_ACCEPT} className="sr-only" id="import-file" onChange={(e) => choose(e.target.files?.[0])} />
            <div className="flex flex-wrap items-center gap-3">
              <Button onClick={() => input.current?.click()} disabled={checking || importing}>
                <Upload className="h-4 w-4" /> {file ? 'Choose another file' : 'Choose file'}
              </Button>
              {file && <span className="flex items-center gap-2 text-sm text-slate-600 dark:text-slate-400"><FileSpreadsheet className="h-4 w-4" /> {file.name}</span>}
              {checking && <span className="text-sm text-slate-500">Checking…</span>}
            </div>
            {error && <Alert tone="danger" title={error} />}
            {preview?.problem && <Alert tone="danger" title={preview.problem} />}
          </CardBody>
        </Card>

        {preview && preview.total > 0 && (
          <Card>
            <CardHeader
              title={importSummary(preview)}
              description={preview.withProblems > 0 ? 'Fix the rows below in your file, save it and choose it again.' : 'Every row is correct.'}
              actions={(
                <div className="flex flex-wrap items-center gap-4">
                  {preview.withProblems > 0 && <Checkbox id="only-problems" label="Only rows with problems" checked={onlyProblems} onChange={(e) => setOnlyProblems(e.target.checked)} />}
                  <Button onClick={run} disabled={!preview.canImport || importing}>
                    {importing ? 'Importing…' : `Import ${preview.total} ${preview.total === 1 ? 'employee' : 'employees'}`}
                  </Button>
                </div>
              )}
            />
            <DataTable
              columns={columns}
              rows={rows}
              rowKey={(r) => String(r.row)}
              rowClassName={(r) => (r.problems.length > 0 ? 'bg-red-50/50 dark:bg-red-950/20' : undefined)}
              empty={<EmptyState title="No rows to show" />}
            />
          </Card>
        )}
      </div>
    </>
  );
}

export default function ImportEmployeesPage() {
  return (
    <RequirePermission permission={Permissions.EmployeesCreate}>
      <ImportEmployees />
    </RequirePermission>
  );
}
