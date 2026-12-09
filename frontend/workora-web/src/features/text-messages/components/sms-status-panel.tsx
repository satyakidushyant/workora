'use client';

import { Send, Settings } from 'lucide-react';
import Link from 'next/link';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { Field, Input } from '@workora/shared/components/ui/input';
import { ApiError } from '@workora/shared/lib/api-error';
import { toast } from '@workora/shared/store/toast.store';
import { looksLikeNumber } from '../format';
import { useSmsStatus } from '../hooks/useTextMessages';
import { SmsMessages as Msg } from '../messages';
import { textMessagesService } from '../services/text-messages.service';

/** Whether notifications are texted, how many employees can get texts, how texts leave, and a test text. */
export function SmsStatusPanel({ onSent }: { onSent: () => void }) {
  const { data, error, isLoading, mutate } = useSmsStatus();
  const [number, setNumber] = useState('');
  const [testing, setTesting] = useState(false);
  const [fieldError, setFieldError] = useState<string | null>(null);

  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !data) return <Skeleton className="h-64" />;

  const test = async () => {
    setTesting(true);
    setFieldError(null);
    try {
      const res = await textMessagesService.sendTest(number.trim());
      if (!res.isSuccess) throw new ApiError(res.message || Msg.TestFailed, 400);
      toast.success(res.message ?? '');
      setNumber('');
      onSent();
    } catch (e) {
      const message = ApiError.from(e).message || Msg.TestFailed;
      setFieldError(message);
      toast.error(message);
    } finally {
      setTesting(false);
    }
  };

  return (
    <div className="space-y-4">
      <Card>
        <CardHeader title={Msg.SwitchTitle} actions={<Badge tone={data.enabled ? 'success' : 'neutral'}>{data.enabled ? Msg.On : Msg.Off}</Badge>} />
        <div className="space-y-2 p-4 text-sm text-slate-600 dark:text-slate-400">
          <p>{data.enabled ? Msg.SwitchOn : Msg.SwitchOff}</p>
          <p className="font-medium text-slate-800 dark:text-slate-200">{Msg.Reach(data.employeesWithNumber, data.employees)}</p>
          <p className="text-xs text-slate-500">{Msg.ReachHint}</p>
        </div>
        <div className="border-t border-slate-100 px-4 py-3 dark:border-slate-800">
          <Button variant="secondary" asChild><Link href="/app/settings"><Settings className="h-4 w-4" aria-hidden /> {Msg.OpenSettings}</Link></Button>
        </div>
      </Card>
      <Card>
        <CardHeader title={Msg.TestTitle} description={Msg.TestIntro} />
        <form className="flex flex-wrap items-end gap-3 p-4" onSubmit={(e) => { e.preventDefault(); if (looksLikeNumber(number)) void test(); }}>
          <Field label={Msg.Number} htmlFor="sms-number" error={fieldError ?? undefined}>
            <Input id="sms-number" type="tel" inputMode="tel" autoComplete="off" className="w-64" maxLength={20} placeholder={Msg.NumberPlaceholder}
              value={number} aria-invalid={fieldError ? true : undefined} onChange={(e) => { setNumber(e.target.value); setFieldError(null); }} />
          </Field>
          <Button type="submit" loading={testing} disabled={!looksLikeNumber(number)}><Send className="h-4 w-4" aria-hidden /> {Msg.SendTest}</Button>
        </form>
      </Card>
      <Card>
        <CardHeader title={Msg.DeliveryTitle} />
        <p className="flex flex-wrap items-center gap-2 p-4 text-sm text-slate-600 dark:text-slate-400">
          <Badge tone={data.delivery === 'Http' ? 'success' : 'warning'}>{data.delivery}</Badge>
          <span>{Msg.Delivery(data.delivery)}</span>
        </p>
      </Card>
    </div>
  );
}
