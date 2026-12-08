'use client';

import { Megaphone, Send } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { Checkbox } from '@workora/shared/components/ui/checkbox';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select, Textarea } from '@workora/shared/components/ui/input';
import { ApiError } from '@workora/shared/lib/api-error';
import { formatDate, formatNumber } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { OrganizationPicker } from '@/features/broadcasts/components/organization-picker';
import { audienceText, kindTone, noticeProblems, organizationsText } from '@/features/broadcasts/format';
import { useBroadcastAudience, useBroadcasts } from '@/features/broadcasts/hooks/useBroadcasts';
import { BroadcastLimits, BroadcastMessages as Msg } from '@/features/broadcasts/messages';
import { broadcastService as svc } from '@/features/broadcasts/services/broadcast.service';
import { BroadcastKind, type Broadcast, type BroadcastKindCode, type ChosenOrganization } from '@/features/broadcasts/types';

const PAGE_SIZE = 20;

const columns: Column<Broadcast>[] = [
  { key: 'sent', header: Msg.Sent, cell: (b) => <span className="whitespace-nowrap text-sm">{formatDate(b.sentAt, 'dd MMM yyyy, HH:mm')}</span> },
  { key: 'notice', header: Msg.Notice, cell: (b) => (
    <span className="block max-w-md">
      <span className="flex items-center gap-2"><Badge tone={kindTone(b.kind)}>{BroadcastKind[b.kind]}</Badge>
        <span className="font-medium text-slate-900 dark:text-slate-100">{b.title}</span></span>
      <span className="mt-1 line-clamp-2 block text-xs text-slate-500">{b.message}</span>
    </span>
  ) },
  { key: 'orgs', header: Msg.Organizations, cell: (b) => <span className="text-sm">{organizationsText(b)}</span> },
  { key: 'admins', header: Msg.Admins, cell: (b) => formatNumber(b.recipientCount), className: 'text-right tabular-nums' },
  { key: 'emails', header: Msg.Emails, cell: (b) => (b.sendEmail ? formatNumber(b.emailCount) : <span className="text-xs text-slate-400">{Msg.NoEmail}</span>), className: 'text-right tabular-nums' },
  { key: 'by', header: Msg.By, cell: (b) => <span className="text-sm">{b.sentByName || '—'}</span> },
];

function NewNotice({ onSent }: { onSent: () => void }) {
  const [title, setTitle] = useState('');
  const [message, setMessage] = useState('');
  const [kind, setKind] = useState<BroadcastKindCode>(1);
  const [all, setAll] = useState(true);
  const [chosen, setChosen] = useState<ChosenOrganization[]>([]);
  const [email, setEmail] = useState(true);
  const [tried, setTried] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const uuids = all ? [] : chosen.map((c) => c.uuid);
  const { data: audience } = useBroadcastAudience(all, uuids);
  const problems = noticeProblems({ title, message, allOrganizations: all, chosen: chosen.length });
  const shown = tried ? problems : {};

  const ask = () => {
    setTried(true);
    if (Object.keys(problems).length === 0) setConfirming(true);
  };
  const send = async () => {
    try {
      const { message: done } = await svc.send({ title: title.trim(), message: message.trim(), kind, allOrganizations: all, organizationUuids: uuids, sendEmail: email });
      toast.success(done || Msg.Sent);
      setTitle(''); setMessage(''); setKind(1); setAll(true); setChosen([]); setTried(false);
      onSent();
    } catch (e) {
      toast.error(ApiError.from(e).message);
      throw e;
    }
  };

  return (
    <Card>
      <CardHeader title={Msg.NewNotice} />
      <div className="grid gap-4 p-5 lg:grid-cols-[1fr_12rem]">
        <Field label={Msg.NoticeTitle} htmlFor="bc-title" error={shown.title} hint={`${Msg.NoticeTitleHint} ${Msg.Count(title.length, BroadcastLimits.TitleMax)}`}>
          <Input id="bc-title" maxLength={BroadcastLimits.TitleMax} value={title} onChange={(e) => setTitle(e.target.value)} />
        </Field>
        <Field label={Msg.Kind} htmlFor="bc-kind">
          <Select id="bc-kind" value={kind} onChange={(e) => setKind(Number(e.target.value) as BroadcastKindCode)}>
            {([1, 2, 3] as const).map((k) => <option key={k} value={k}>{BroadcastKind[k]}</option>)}
          </Select>
        </Field>
        <Field label={Msg.Message} htmlFor="bc-message" className="lg:col-span-2" error={shown.message} hint={Msg.Count(message.length, BroadcastLimits.MessageMax)}>
          <Textarea id="bc-message" rows={5} maxLength={BroadcastLimits.MessageMax} value={message} onChange={(e) => setMessage(e.target.value)} />
        </Field>
        <fieldset className="space-y-2 lg:col-span-2">
          <legend className="mb-1 text-sm font-medium text-slate-700 dark:text-slate-300">{Msg.SendTo}</legend>
          <div className="flex flex-wrap gap-4">
            {[{ v: true, label: Msg.AllOrganizations }, { v: false, label: Msg.ChosenOrganizations }].map((o) => (
              <label key={String(o.v)} className="inline-flex items-center gap-2 text-sm">
                <input type="radio" name="bc-audience" checked={all === o.v} onChange={() => setAll(o.v)} /> {o.label}
              </label>
            ))}
          </div>
          {!all && <OrganizationPicker chosen={chosen} onChange={setChosen} />}
          {shown.organizations && <p role="alert" className="text-xs text-red-600">{shown.organizations}</p>}
        </fieldset>
        <div className="lg:col-span-2"><Checkbox label={Msg.AlsoEmail} hint={Msg.AlsoEmailHint} checked={email} onChange={(e) => setEmail(e.target.checked)} /></div>
        <div className="flex flex-wrap items-center gap-3 lg:col-span-2">
          <Button onClick={ask}><Send className="h-4 w-4" aria-hidden /> {Msg.Send}</Button>
          {audience && <span className="text-sm text-slate-600 dark:text-slate-400" aria-live="polite">{audienceText(audience, email)}
            {!all && audience.withoutAdmins > 0 && <span className="block text-xs text-amber-700 dark:text-amber-400">{Msg.AudienceSkipped(audience.withoutAdmins)}</span>}</span>}
        </div>
      </div>
      <ConfirmModal open={confirming} onOpenChange={setConfirming} title={Msg.ConfirmTitle} confirmLabel={Msg.Send} onConfirm={send}
        description={audience ? Msg.ConfirmText(audienceText(audience, email)) : undefined} />
    </Card>
  );
}

export default function BroadcastsPage() {
  const [page, setPage] = useState(1);
  const { data, error, isLoading, mutate } = useBroadcasts(page, PAGE_SIZE);
  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description} />
      <div className="space-y-6">
        <NewNotice onSent={() => { setPage(1); void mutate(); }} />
        <Card>
          <CardHeader title={Msg.Sent} />
          <DataTable columns={columns} rows={data?.items} rowKey={(b) => String(b.id)} loading={isLoading} error={error?.message} onRetry={() => mutate()}
            empty={<EmptyState title={Msg.NoneSent} icon={<Megaphone className="h-8 w-8 text-slate-400" aria-hidden />} />} />
          {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
        </Card>
      </div>
    </>
  );
}
