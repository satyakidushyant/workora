'use client';

import { Eye, RotateCcw } from 'lucide-react';
import { useRef, useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { EmptyState, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input, Textarea } from '@workora/shared/components/ui/input';
import { Modal } from '@workora/shared/components/ui/modal';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import type { ApiResponse } from '@workora/shared/types/api';
import { day } from '@/features/audit/format';
import { insertAt, placeholdersIn, unknownPlaceholders } from '../format';
import { useEmailTemplates } from '../hooks/useEmails';
import { EmailMessages as Msg } from '../messages';
import { emailsService } from '../services/emails.service';
import type { EmailPreview, EmailTemplate } from '../types';

/** One email's wording: subject, text, placeholder chips, preview and going back to Workora's wording. */
function TemplateCard({ t, onSaved }: { t: EmailTemplate; onSaved: () => Promise<unknown> }) {
  const [subject, setSubject] = useState<string | null>(null);
  const [body, setBody] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [previewing, setPreviewing] = useState(false);
  const [preview, setPreview] = useState<EmailPreview | null>(null);
  const [confirm, setConfirm] = useState(false);
  const area = useRef<HTMLTextAreaElement>(null);

  const s = subject ?? t.subject;
  const b = body ?? t.body;
  const dirty = s !== t.subject || b !== t.body;
  const unknown = unknownPlaceholders(s, b, t.placeholders);
  const missingLink = t.needsLink && !placeholdersIn(b).includes('link');
  const id = `et-${t.kind}`;

  const apply = async (call: () => Promise<ApiResponse<EmailTemplate>>, failed: string) => {
    try {
      const res = await call();
      if (!res.isSuccess || !res.data) throw new ApiError(res.message || failed, 400);
      await onSaved();
      setSubject(null);
      setBody(null);
      toast.success(res.message ?? '');
    } catch (e) {
      toast.error(ApiError.from(e).message || failed);
      throw e;
    }
  };
  const save = async () => {
    setSaving(true);
    try { await apply(() => emailsService.saveTemplate(t.kind, s, b), Msg.SaveFailed); } catch { /* reported */ } finally { setSaving(false); }
  };
  const show = async () => {
    setPreviewing(true);
    try {
      setPreview(await emailsService.preview(t.kind, s, b));
    } catch (e) {
      toast.error(ApiError.from(e).message || Msg.PreviewFailed);
    } finally {
      setPreviewing(false);
    }
  };
  const add = (name: string) => {
    const el = area.current;
    const next = insertAt(b, el?.selectionStart ?? null, el?.selectionEnd ?? null, name);
    setBody(next.text);
    requestAnimationFrame(() => { el?.focus(); el?.setSelectionRange(next.cursor, next.cursor); });
  };

  return (
    <Card>
      <CardHeader title={t.name} description={t.description}
        actions={<Badge tone={t.isCustom ? 'info' : 'neutral'}>{t.isCustom ? Msg.Custom : Msg.Standard}</Badge>} />
      <div className="space-y-4 p-4">
        <Field label={Msg.Subject} htmlFor={`${id}-subject`}>
          <Input id={`${id}-subject`} maxLength={200} value={s} onChange={(e) => setSubject(e.target.value)} />
        </Field>
        <Field label={Msg.Body} htmlFor={`${id}-body`} hint={Msg.BodyHint}
          error={unknown.length ? `${unknown.map((p) => `{{${p}}}`).join(', ')}: ${Msg.Placeholders.toLowerCase()} not known` : missingLink ? Msg.LinkNeeded : undefined}>
          <Textarea ref={area} id={`${id}-body`} rows={9} maxLength={5000} className="font-mono text-[13px]" value={b}
            aria-invalid={unknown.length > 0 || missingLink ? true : undefined} onChange={(e) => setBody(e.target.value)} />
        </Field>
        <div>
          <p className="mb-1 text-sm font-medium text-slate-700 dark:text-slate-300">{Msg.Placeholders}</p>
          <div className="flex flex-wrap gap-1.5">
            {t.placeholders.map((p) => (
              <button key={p} type="button" onClick={() => add(p)}
                className="rounded-md border border-slate-200 px-2 py-0.5 font-mono text-xs text-slate-700 hover:bg-slate-100 dark:border-slate-700 dark:text-slate-300 dark:hover:bg-slate-800">
                {`{{${p}}}`}
              </button>
            ))}
          </div>
          <p className="mt-1 text-xs text-slate-500">{Msg.PlaceholdersHint}</p>
        </div>
      </div>
      <div className="flex flex-wrap items-center gap-2 border-t border-slate-100 px-4 py-3 dark:border-slate-800">
        <Button loading={saving} disabled={!dirty || unknown.length > 0 || missingLink} onClick={save}>{Msg.Save}</Button>
        <Button variant="secondary" disabled={!dirty || saving} onClick={() => { setSubject(null); setBody(null); }}>{Msg.Discard}</Button>
        <Button variant="secondary" loading={previewing} disabled={unknown.length > 0} onClick={show}><Eye className="h-4 w-4" aria-hidden /> {Msg.Preview}</Button>
        {t.isCustom && (
          <Button variant="ghost" onClick={() => setConfirm(true)}><RotateCcw className="h-4 w-4" aria-hidden /> {Msg.Reset}</Button>
        )}
        {t.updatedAt && <span className="ml-auto text-xs text-slate-500">{Msg.LastChanged(day(t.updatedAt))}</span>}
      </div>
      <Modal wide open={preview !== null} onOpenChange={(v) => !v && setPreview(null)} title={Msg.PreviewTitle(t.name)}
        footer={<Button variant="secondary" onClick={() => setPreview(null)}>{Msg.Close}</Button>}>
        {preview && (
          <div className="space-y-3">
            <dl className="grid grid-cols-[auto_1fr] gap-x-3 gap-y-1 text-sm">
              <dt className="text-slate-500">{Msg.PreviewFrom}</dt><dd>{preview.fromName}</dd>
              {preview.replyTo && <><dt className="text-slate-500">{Msg.PreviewReplyTo}</dt><dd className="break-all">{preview.replyTo}</dd></>}
              <dt className="text-slate-500">{Msg.PreviewSubject}</dt><dd className="font-medium">{preview.subject}</dd>
            </dl>
            {/* The HTML is built and escaped by the server; the frame still runs no scripts and opens no links. */}
            <iframe title={Msg.PreviewFrame} sandbox="" srcDoc={preview.html} className="h-96 w-full rounded-md border border-slate-200 bg-white dark:border-slate-700" />
          </div>
        )}
      </Modal>
      <ConfirmModal open={confirm} onOpenChange={setConfirm} title={Msg.ResetTitle} description={Msg.ResetText} confirmLabel={Msg.Reset} danger
        onConfirm={() => apply(() => emailsService.resetTemplate(t.kind), Msg.ResetFailed)} />
    </Card>
  );
}

/** The emails the company may word itself. */
export function TemplatesPanel() {
  const { data, error, isLoading, mutate } = useEmailTemplates();
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <Skeleton className="h-96" />;
  if (data.length === 0) return <EmptyState title={Msg.Standard} />;
  return <div className="space-y-4">{data.map((t) => <TemplateCard key={`${t.kind}-${t.updatedAt ?? ''}`} t={t} onSaved={() => mutate()} />)}</div>;
}
