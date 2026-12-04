'use client';

import { Download } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { Button } from '@workora/shared/components/ui/button';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { ReportMessages } from '../messages';
import { reportService } from '../services/report.service';
import type { ReportKind, ReportQuery } from '../types';
import { useReports } from './report-context';

/** The report's choices (children), the all-companies switch and the Excel download, in one row above the report. */
export function ReportToolbar({ kind, query, children }: { kind: ReportKind; query: ReportQuery; children?: ReactNode }) {
  const { options, allCompanies, setAllCompanies } = useReports();
  const [busy, setBusy] = useState(false);

  const download = async () => {
    setBusy(true);
    try {
      await reportService.download(kind, { ...query, allCompanies });
      toast.success(ReportMessages.Downloaded);
    } catch (e) {
      toast.error(ApiError.from(e).message || ReportMessages.DownloadFailed);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="mb-6 flex flex-wrap items-end gap-4">
      {children}
      {options.canSeeAllCompanies && (
        <div className="pb-2">
          <Checkbox id="rep-all" label="All companies" checked={allCompanies} onChange={(e) => setAllCompanies(e.target.checked)} />
        </div>
      )}
      {options.canExport && (
        <Button variant="secondary" className="ml-auto" loading={busy} onClick={download}>
          <Download className="h-4 w-4" aria-hidden /> Excel
        </Button>
      )}
    </div>
  );
}
