'use client';

import { useState } from 'react';
import { FileDown, Printer } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { formatMoney, payDaysText, periodLabel } from '../format';
import { PayrollMessages } from '../messages';
import { PaymentStatus, type Payslip, type PayslipItem } from '../types';

function Lines({ title, items, total }: { title: string; items: PayslipItem[]; total: number }) {
  return (
    <div>
      <h3 className="mb-2 text-xs font-semibold uppercase text-slate-500">{title}</h3>
      <dl className="divide-y divide-slate-100 text-sm dark:divide-slate-800">
        {items.length === 0 && <p className="py-1.5 text-slate-500">None</p>}
        {items.map((i) => (
          <div key={i.id} className="flex justify-between gap-4 py-1.5">
            <dt className="text-slate-600 dark:text-slate-300">{i.componentName}</dt>
            <dd className="tabular-nums text-slate-900 dark:text-slate-100">{formatMoney(i.amount)}</dd>
          </div>
        ))}
        <div className="flex justify-between gap-4 py-1.5 font-medium">
          <dt>Total</dt>
          <dd className="tabular-nums">{formatMoney(total)}</dd>
        </div>
      </dl>
    </div>
  );
}

/** One payslip: earnings, deductions and net pay. With `onDownloadPdf`, it offers the payslip as a PDF too. */
export function PayslipModal({ payslip, onOpenChange, onDownloadPdf }: {
  payslip: Payslip | null;
  onOpenChange: (v: boolean) => void;
  onDownloadPdf?: (payslip: Payslip) => Promise<void>;
}) {
  const [saving, setSaving] = useState(false);
  if (!payslip) return <Modal open={false} onOpenChange={onOpenChange} title="" />;
  const p = payslip;
  const downloadPdf = async () => {
    if (!onDownloadPdf) return;
    setSaving(true);
    try {
      await onDownloadPdf(p);
      toast.success(PayrollMessages.PayslipPdfDownloaded);
    } catch (e) {
      toast.error(ApiError.from(e).message);
    } finally {
      setSaving(false);
    }
  };
  const earnings = p.items.filter((i) => i.type === 1);
  const deductions = p.items.filter((i) => i.type === 2);
  const days = payDaysText(p.paidDays, p.lopDays);
  return (
    <Modal
      open
      onOpenChange={onOpenChange}
      title={`${p.isOffCycle ? 'Off-cycle payslip' : 'Payslip'} · ${periodLabel(p.periodMonth, p.periodYear)}`}
      description={`${p.employeeName} · ${p.employeeCode}`}
      footer={
        <>
          {onDownloadPdf && <Button variant="secondary" loading={saving} onClick={downloadPdf}><FileDown className="h-4 w-4" /> Download PDF</Button>}
          <Button variant="secondary" onClick={() => window.print()}><Printer className="h-4 w-4" /> Print</Button>
        </>
      }
    >
      <div className="space-y-5">
        {days && <p className="text-sm text-slate-600 dark:text-slate-300">{days}</p>}
        <div className="grid gap-5 sm:grid-cols-2">
          <Lines title="Earnings" items={earnings} total={p.grossSalary} />
          <Lines title="Deductions" items={deductions} total={p.totalDeductions} />
        </div>
        <div className="flex items-center justify-between rounded-lg bg-slate-50 px-4 py-3 dark:bg-slate-800/60">
          <div>
            <p className="text-sm text-slate-500">Net pay</p>
            <p className="text-xl font-semibold tabular-nums text-slate-900 dark:text-slate-50">{formatMoney(p.netSalary)}</p>
          </div>
          <div className="text-right text-sm">
            <Badge tone={p.paymentStatus === 2 ? 'success' : p.paymentStatus === 3 ? 'danger' : 'neutral'}>{PaymentStatus[p.paymentStatus]}</Badge>
            {p.paymentDate && <p className="mt-1 text-slate-500">{formatDate(p.paymentDate)}</p>}
          </div>
        </div>
      </div>
    </Modal>
  );
}
