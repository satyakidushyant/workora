'use client';

import { EmptyState } from '@workora/shared/components/ui/feedback';
import { PayrollReport } from '@/features/reports/components/payroll-report';
import { useReports } from '@/features/reports/components/report-context';

export default function Page() {
  const { options } = useReports();
  return options.canSeePayroll ? <PayrollReport /> : <EmptyState title="Payroll cost" description="Payroll cost is shown only to people with payroll access." />;
}
