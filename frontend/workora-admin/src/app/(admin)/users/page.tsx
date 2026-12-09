'use client';

import { UserPlus, Users } from 'lucide-react';
import { useState } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Field, Input, Select } from '@workora/shared/components/ui/input';
import { formatDate } from '@workora/shared/lib/utils';
import { ChangeRoleModal, InviteStaffModal, StaffActionConfirm, type StaffAction } from '@/features/staff/components/staff-modals';
import { roleTone, staffActions, staffName } from '@/features/staff/format';
import { useStaff } from '@/features/staff/hooks/useStaff';
import { StaffLimits, StaffMessages as Msg } from '@/features/staff/messages';
import type { StaffQuery, StaffUser } from '@/features/staff/types';

type Shown = 'all' | 'active' | 'inactive';

export default function StaffPage() {
  const [search, setSearch] = useState('');
  const [shown, setShown] = useState<Shown>('all');
  const [inviting, setInviting] = useState(false);
  const [roleOf, setRoleOf] = useState<StaffUser | null>(null);
  const [pending, setPending] = useState<{ user: StaffUser; action: StaffAction } | null>(null);
  const q: StaffQuery = { search: search.trim() || undefined, isActive: shown === 'all' ? undefined : shown === 'active' };
  const { data, error, isLoading, mutate } = useStaff(q);
  const refresh = () => { void mutate(); };

  const columns: Column<StaffUser>[] = [
    { key: 'person', header: Msg.Person, cell: (u) => (
      <span className="block">
        <span className="flex items-center gap-2 font-medium text-slate-900 dark:text-slate-100">{staffName(u)}
          {u.isYou && <Badge tone="info">{Msg.You}</Badge>}</span>
        <span className="block text-xs text-slate-500">{u.email}</span>
      </span>
    ) },
    { key: 'role', header: Msg.Role, cell: (u) => <Badge tone={roleTone(u.role)}>{u.role || '—'}</Badge> },
    { key: 'state', header: Msg.State, cell: (u) => (
      <span className="flex flex-wrap gap-1">
        <Badge tone={u.isActive ? 'success' : 'neutral'}>{u.isActive ? Msg.Active : Msg.Inactive}</Badge>
        {u.isActive && u.invitationPending && <Badge tone="warning">{Msg.InvitationOpen}</Badge>}
        {u.isLockedOut && <Badge tone="danger">{Msg.LockedOut}</Badge>}
      </span>
    ) },
    { key: 'since', header: Msg.Since, cell: (u) => <span className="whitespace-nowrap text-sm">{formatDate(u.createdAt, 'dd MMM yyyy')}</span> },
    { key: 'actions', header: Msg.Actions, className: 'text-right', cell: (u) => {
      const actions = staffActions(u);
      if (actions.length === 0) return <span className="text-xs text-slate-400">{Msg.OwnAccount}</span>;
      return (
        <span className="flex flex-wrap justify-end gap-2">
          {actions.includes('role') && <Button size="sm" variant="secondary" onClick={() => setRoleOf(u)}>{Msg.ChangeRole}</Button>}
          {actions.includes('resend') && <Button size="sm" variant="ghost" onClick={() => setPending({ user: u, action: 'resend' })}>{Msg.ResendInvitation}</Button>}
          {actions.includes('deactivate') && <Button size="sm" variant="ghost" onClick={() => setPending({ user: u, action: 'deactivate' })}>{Msg.Deactivate}</Button>}
          {actions.includes('activate') && <Button size="sm" variant="secondary" onClick={() => setPending({ user: u, action: 'activate' })}>{Msg.Activate}</Button>}
        </span>
      );
    } },
  ];

  return (
    <>
      <PageHeader title={Msg.Title} description={Msg.Description}
        actions={<Button onClick={() => setInviting(true)}><UserPlus className="h-4 w-4" aria-hidden /> {Msg.Invite}</Button>} />
      <Card>
        <div className="flex flex-wrap items-end gap-4 border-b border-slate-200 p-4 dark:border-slate-800">
          <Field label={Msg.Search} htmlFor="st-search" className="w-full max-w-xs">
            <Input id="st-search" type="search" placeholder={Msg.SearchPlaceholder} maxLength={StaffLimits.SearchMax} value={search} onChange={(e) => setSearch(e.target.value)} />
          </Field>
          <Field label={Msg.Show} htmlFor="st-shown" className="w-44">
            <Select id="st-shown" value={shown} onChange={(e) => setShown(e.target.value as Shown)}>
              <option value="all">{Msg.All}</option>
              <option value="active">{Msg.ActiveOnly}</option>
              <option value="inactive">{Msg.InactiveOnly}</option>
            </Select>
          </Field>
        </div>
        <DataTable columns={columns} rows={data} rowKey={(u) => u.uuid} loading={isLoading} error={error?.message} onRetry={refresh}
          empty={<EmptyState title={Msg.NoneFound} icon={<Users className="h-8 w-8 text-slate-400" aria-hidden />} />} />
      </Card>
      <InviteStaffModal open={inviting} onOpenChange={setInviting} onDone={refresh} />
      <ChangeRoleModal user={roleOf} onClose={() => setRoleOf(null)} onDone={refresh} />
      <StaffActionConfirm user={pending?.user ?? null} action={pending?.action ?? null} onClose={() => setPending(null)} onDone={refresh} />
    </>
  );
}
