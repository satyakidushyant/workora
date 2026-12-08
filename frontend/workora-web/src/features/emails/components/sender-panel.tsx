'use client';

import { Send } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { orNull } from '../format';
import { useEmailSettings } from '../hooks/useEmails';
import { EmailMessages as Msg } from '../messages';
import { emailsService } from '../services/emails.service';

/** The sender name and reply-to (empty: the company's), how emails leave this Workora, and a test email to the caller. */
export function SenderPanel({ onSent }: { onSent: () => void }) {
  const { data, error, isLoading, mutate } = useEmailSettings();
  const [fromName, setFromName] = useState<string | null>(null);
  const [replyTo, setReplyTo] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [testing, setTesting] = useState(false);
  const [fieldError, setFieldError] = useState<string | null>(null);

  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <Skeleton className="h-64" />;

  const name = fromName ?? data.fromName ?? '';
  const reply = replyTo ?? data.replyTo ?? '';
  const dirty = orNull(name) !== data.fromName || orNull(reply) !== data.replyTo;
  const discard = () => { setFromName(null); setReplyTo(null); setFieldError(null); };

  const save = async () => {
    setSaving(true);
    setFieldError(null);
    try {
      const res = await emailsService.saveSettings(orNull(name), orNull(reply));
      if (!res.isSuccess || !res.data) throw new ApiError(res.message || Msg.SaveFailed, 400);
      await mutate(res.data, { revalidate: false });
      discard();
      toast.success(res.message ?? '');
    } catch (e) {
      const message = ApiError.from(e).message || Msg.SaveFailed;
      setFieldError(message);
      toast.error(message);
    } finally {
      setSaving(false);
    }
  };

  const test = async () => {
    setTesting(true);
    try {
      const res = await emailsService.sendTest();
      if (!res.isSuccess) throw new ApiError(res.message || Msg.TestFailed, 400);
      toast.success(res.message ?? '');
      onSent();
    } catch (e) {
      toast.error(ApiError.from(e).message || Msg.TestFailed);
    } finally {
      setTesting(false);
    }
  };

  return (
    <div className="space-y-4">
      <Card>
        <CardHeader title={Msg.SenderTitle} description={Msg.SenderIntro} />
        <div className="grid gap-4 p-4 sm:grid-cols-2">
          <Field label={Msg.FromName} htmlFor="em-from" hint={Msg.DefaultIs(data.defaultFromName)}>
            <Input id="em-from" maxLength={150} placeholder={data.defaultFromName} value={name} onChange={(e) => setFromName(e.target.value)} />
          </Field>
          <Field label={Msg.ReplyTo} htmlFor="em-reply" error={fieldError ?? undefined} hint={`${Msg.ReplyToHint} ${Msg.DefaultIs(data.defaultReplyTo)}`}>
            <Input id="em-reply" type="email" maxLength={256} placeholder={data.defaultReplyTo ?? ''} value={reply}
              aria-invalid={fieldError ? true : undefined} onChange={(e) => setReplyTo(e.target.value)} />
          </Field>
        </div>
        <div className="flex flex-wrap gap-2 border-t border-slate-100 px-4 py-3 dark:border-slate-800">
          <Button loading={saving} disabled={!dirty} onClick={save}>{Msg.Save}</Button>
          <Button variant="secondary" disabled={!dirty || saving} onClick={discard}>{Msg.Discard}</Button>
          <Button variant="secondary" className="ml-auto" loading={testing} disabled={dirty} onClick={test}>
            <Send className="h-4 w-4" aria-hidden /> {Msg.SendTest}
          </Button>
        </div>
      </Card>
      <Card>
        <CardHeader title={Msg.DeliveryTitle} />
        <div className="space-y-2 p-4 text-sm text-slate-600 dark:text-slate-400">
          <p className="flex flex-wrap items-center gap-2">
            <Badge tone={data.delivery === 'Smtp' ? 'success' : 'warning'}>{data.delivery}</Badge>
            <span>{Msg.Delivery(data.delivery)}</span>
          </p>
          <p>{Msg.NotificationsSwitch}</p>
        </div>
      </Card>
    </div>
  );
}
