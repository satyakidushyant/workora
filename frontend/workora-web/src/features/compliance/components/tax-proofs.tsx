'use client';

import { useEffect, useRef, useState } from 'react';
import { FileText, Trash2, Upload } from 'lucide-react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader } from '@workora/shared/components/ui/card';
import { Alert } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { fileSizeLabel } from '@/features/documents/format';
import { formatMoney } from '@/features/payroll/format';
import { PROOF_ACCEPT, proofProblem, proofTone } from '../format';
import { useRefreshCompliance } from '../hooks/useCompliance';
import { ComplianceMessages } from '../messages';
import { complianceService as svc } from '../services/compliance.service';
import { TaxProofSection, TaxProofStatus, type MyTaxDeclaration, type TaxDeclaration, type TaxProof, type TaxProofSectionCode } from '../types';

/** Each section with its declared, verified and still-to-check amounts, and what tax uses. */
function SectionTotals({ d }: { d: TaxDeclaration }) {
  const rows = d.sections.filter((s) => s.declared > 0 || s.verified > 0 || s.pending > 0);
  if (rows.length === 0) return null;
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-sm">
        <thead>
          <tr className="text-left text-xs uppercase text-slate-500">
            <th className="py-1.5 pr-3 font-medium">Section</th>
            <th className="py-1.5 pr-3 text-right font-medium">Declared</th>
            <th className="py-1.5 pr-3 text-right font-medium">Verified</th>
            <th className="py-1.5 pr-3 text-right font-medium">To check</th>
            <th className="py-1.5 text-right font-medium">Used for tax</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
          {rows.map((s) => (
            <tr key={s.section}>
              <td className="py-1.5 pr-3 text-slate-700 dark:text-slate-200">{TaxProofSection[s.section]}</td>
              <td className="py-1.5 pr-3 text-right tabular-nums">{formatMoney(s.declared)}</td>
              <td className="py-1.5 pr-3 text-right tabular-nums">{formatMoney(s.verified)}</td>
              <td className="py-1.5 pr-3 text-right tabular-nums">{formatMoney(s.pending)}</td>
              <td className="py-1.5 text-right font-medium tabular-nums">{formatMoney(s.allowed)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function ProofLine({ p, onOpen, actions }: { p: TaxProof; onOpen: () => void; actions?: React.ReactNode }) {
  return (
    <li className="flex flex-wrap items-start justify-between gap-3 py-3">
      <div className="min-w-0 flex-1">
        <p className="flex flex-wrap items-center gap-2 text-sm">
          <span className="font-medium text-slate-900 dark:text-slate-100">{TaxProofSection[p.section]}</span>
          <span className="tabular-nums text-slate-700 dark:text-slate-200">{formatMoney(p.amount)}</span>
          <Badge tone={proofTone(p.status)}>{TaxProofStatus[p.status]}</Badge>
        </p>
        {p.description && <p className="text-sm text-slate-600 dark:text-slate-300">{p.description}</p>}
        <button type="button" onClick={onOpen} className="mt-0.5 inline-flex items-center gap-1 text-xs text-brand-600 hover:underline dark:text-brand-400">
          <FileText className="h-3.5 w-3.5" /> {p.fileName} · {fileSizeLabel(p.sizeBytes)} · {formatDate(p.uploadedAt)}
        </button>
        {p.status === 3 && p.reviewerComments && <p className="mt-1 text-sm text-red-700 dark:text-red-400">{p.reviewerComments}</p>}
      </div>
      {actions && <div className="flex shrink-0 gap-2">{actions}</div>}
    </li>
  );
}

const open = async (load: () => Promise<void>) => {
  try { await load(); } catch (e) { toast.error(ApiError.from(e).message); }
};

/** The employee's own proofs for an old-regime declaration: upload, see Finance's checks and take back unchecked ones (FR-29.5). */
export function MyProofsCard({ data }: { data: MyTaxDeclaration }) {
  const refresh = useRefreshCompliance();
  const d = data.declaration;
  const declared = d?.sections.filter((s) => s.declared > 0) ?? [];
  const fileRef = useRef<HTMLInputElement>(null);
  const [section, setSection] = useState<TaxProofSectionCode | ''>('');
  const [amount, setAmount] = useState('');
  const [description, setDescription] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [removing, setRemoving] = useState<number | null>(null);

  useEffect(() => { setSection(''); setAmount(''); setDescription(''); setFile(null); setError(null); }, [data.financialYearStart]);

  if (!d || d.regime !== 1) return null;
  const closed = !!d.proofsClosedAt;
  const yearOpen = data.canEdit || d.status === 2;

  const upload = async (e: React.FormEvent) => {
    e.preventDefault();
    const value = Number(amount);
    const problem = !section ? ComplianceMessages.ChooseProofSection
      : !(value > 0) ? ComplianceMessages.EnterProofAmount
      : proofProblem(file);
    if (problem) { setError(problem); return; }
    setError(null);
    setSaving(true);
    try {
      await svc.addMyProof({ financialYearStart: data.financialYearStart, section: section as TaxProofSectionCode, amount: value, description, file: file! });
      toast.success(ComplianceMessages.ProofUploaded, ComplianceMessages.FinanceWillCheckIt);
      setSection(''); setAmount(''); setDescription(''); setFile(null);
      if (fileRef.current) fileRef.current.value = '';
      await refresh();
    } catch (err) {
      setError(ApiError.from(err).message);
    } finally {
      setSaving(false);
    }
  };

  const remove = async (p: TaxProof) => {
    setRemoving(p.id);
    try {
      await svc.deleteMyProof(p.id);
      toast.success(ComplianceMessages.ProofRemoved);
      await refresh();
    } catch (err) {
      toast.error(ApiError.from(err).message);
    } finally {
      setRemoving(null);
    }
  };

  return (
    <Card>
      <CardHeader title="Proofs" description="Upload receipts and certificates for what you declared. Finance checks each one." />
      <CardBody className="space-y-4">
        {closed
          ? <Alert tone="info" title="Finance has closed proof checking">Tax for the rest of the year is worked out from the verified proofs.</Alert>
          : <p className="text-sm text-slate-600 dark:text-slate-300">Until Finance closes proof checking, tax follows the amounts you declared. After that, only what your verified proofs show counts, up to what you declared.</p>}
        <SectionTotals d={d} />
        {d.proofs.length > 0 && (
          <ul className="divide-y divide-slate-100 dark:divide-slate-800">
            {d.proofs.map((p) => (
              <ProofLine key={p.id} p={p} onOpen={() => open(() => svc.openMyProof(p.id))}
                actions={!closed && p.status === 1 && (
                  <Button size="sm" variant="ghost" loading={removing === p.id} onClick={() => remove(p)} aria-label={`Remove ${p.fileName}`}>
                    <Trash2 className="h-4 w-4" />
                  </Button>
                )} />
            ))}
          </ul>
        )}
        {!closed && yearOpen && declared.length > 0 && (
          <form onSubmit={upload} noValidate className="space-y-3 rounded-lg border border-slate-200 p-4 dark:border-slate-800">
            {error && <Alert tone="danger" title={error} />}
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Section" htmlFor="pf-section">
                <Select id="pf-section" value={section} onChange={(e) => setSection(e.target.value ? Number(e.target.value) as TaxProofSectionCode : '')}>
                  <option value="">Choose…</option>
                  {declared.map((s) => <option key={s.section} value={s.section}>{TaxProofSection[s.section]}</option>)}
                </Select>
              </Field>
              <Field label="Amount it shows" htmlFor="pf-amount">
                <Input id="pf-amount" type="number" min={1} step="1" value={amount} onChange={(e) => setAmount(e.target.value)} />
              </Field>
            </div>
            <Field label="What it is" htmlFor="pf-desc" hint="For example LIC premium, or rent for April to June.">
              <Textarea id="pf-desc" rows={1} maxLength={200} value={description} onChange={(e) => setDescription(e.target.value)} />
            </Field>
            <Field label="File" htmlFor="pf-file" hint="PDF, JPG or PNG, up to 5 MB.">
              <Input id="pf-file" ref={fileRef} type="file" accept={PROOF_ACCEPT} onChange={(e) => setFile(e.target.files?.[0] ?? null)} />
            </Field>
            <div className="flex justify-end">
              <Button type="submit" loading={saving}><Upload className="h-4 w-4" /> Upload proof</Button>
            </div>
          </form>
        )}
      </CardBody>
    </Card>
  );
}

/** Finance's view of a declaration's proofs: open each, verify or reject it, and close or reopen proof checking. */
export function ProofChecks({ declaration: d, canReview, onChange }: {
  declaration: TaxDeclaration; canReview: boolean; onChange: (d: TaxDeclaration) => void;
}) {
  const refresh = useRefreshCompliance();
  const [busy, setBusy] = useState<string | null>(null);
  const [rejecting, setRejecting] = useState<number | null>(null);
  const [reason, setReason] = useState('');
  const [error, setError] = useState<string | null>(null);

  const closed = !!d.proofsClosedAt;
  const act = async (key: string, run: () => Promise<TaxDeclaration>, done: string) => {
    setBusy(key);
    setError(null);
    try {
      onChange(await run());
      toast.success(done);
      setRejecting(null);
      setReason('');
      await refresh();
    } catch (e) {
      setError(ApiError.from(e).message);
    } finally {
      setBusy(null);
    }
  };

  if (d.regime !== 1) return null;
  return (
    <section className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="text-sm font-semibold text-slate-900 dark:text-slate-100">
          Proofs {closed && <Badge tone="success">Checking closed {formatDate(d.proofsClosedAt!)}</Badge>}
        </h3>
        {canReview && (closed
          ? <Button size="sm" variant="secondary" loading={busy === 'reopen'} onClick={() => act('reopen', () => svc.reopenProofs(d.id), ComplianceMessages.ProofCheckingReopened)}>Reopen checking</Button>
          : <Button size="sm" variant="secondary" loading={busy === 'close'} disabled={d.status !== 2 || d.proofsPending > 0}
              title={d.status !== 2 ? ComplianceMessages.VerifyDeclarationFirst : d.proofsPending > 0 ? ComplianceMessages.CheckEveryProofFirst : undefined}
              onClick={() => act('close', () => svc.closeProofs(d.id), ComplianceMessages.ProofCheckingClosed)}>Close checking</Button>)}
      </div>
      {error && <Alert tone="danger" title={error} />}
      <SectionTotals d={d} />
      {d.proofs.length === 0 ? <p className="text-sm text-slate-500">No proofs uploaded yet.</p> : (
        <ul className="divide-y divide-slate-100 dark:divide-slate-800">
          {d.proofs.map((p) => (
            <ProofLine key={p.id} p={p} onOpen={() => open(() => svc.openProof(d.id, p.id))}
              actions={canReview && !closed && (rejecting === p.id ? null : <>
                {p.status !== 3 && <Button size="sm" variant="secondary" onClick={() => { setRejecting(p.id); setReason(''); }}>Reject</Button>}
                {p.status !== 2 && <Button size="sm" loading={busy === `v${p.id}`} onClick={() => act(`v${p.id}`, () => svc.verifyProof(d.id, p.id), ComplianceMessages.ProofVerified)}>Verify</Button>}
              </>)} />
          ))}
        </ul>
      )}
      {rejecting !== null && (
        <div className="space-y-2 rounded-lg border border-slate-200 p-3 dark:border-slate-800">
          <Field label="Why it is not accepted" htmlFor="pc-reason" hint="The employee is told this.">
            <Textarea id="pc-reason" rows={2} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} />
          </Field>
          <div className="flex justify-end gap-2">
            <Button size="sm" variant="ghost" onClick={() => setRejecting(null)}>Cancel</Button>
            <Button size="sm" variant="danger" loading={busy === `r${rejecting}`} disabled={!reason.trim()}
              onClick={() => act(`r${rejecting}`, () => svc.rejectProof(d.id, rejecting, reason.trim()), ComplianceMessages.ProofRejected)}>Reject proof</Button>
          </div>
        </div>
      )}
    </section>
  );
}
