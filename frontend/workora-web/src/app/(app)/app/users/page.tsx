'use client';

import { Plus, Search } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Can } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, Pagination, type Column } from '@workora/shared/components/ui/data-table';
import { EmptyState } from '@workora/shared/components/ui/feedback';
import { Input, Select } from '@workora/shared/components/ui/input';
import { Permissions } from '@workora/shared/constants/permissions';
import { CreateUserModal } from '@/features/users/components/create-user-modal';
import { useUsers } from '@/features/users/hooks/useUsers';
import type { User } from '@/features/users/types';
import { useDebounce } from '@workora/shared/hooks/useDebounce';
import { formatDate, initials } from '@workora/shared/lib/utils';

const PAGE_SIZE = 20;

const columns: Column<User>[] = [
  {
    key: 'name',
    header: 'User',
    cell: (u) => (
      <div className="flex items-center gap-3">
        <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-slate-100 text-xs font-semibold text-slate-600 dark:bg-slate-800 dark:text-slate-300">{initials(u.firstName, u.lastName)}</span>
        <div className="min-w-0">
          <p className="truncate font-medium text-slate-900 dark:text-slate-100">{u.fullName}</p>
          <p className="truncate text-xs text-slate-500">{u.email}</p>
        </div>
      </div>
    ),
  },
  { key: 'roles', header: 'Roles', cell: (u) => <div className="flex flex-wrap gap-1">{u.roles.length ? u.roles.map((r) => <Badge key={r}>{r}</Badge>) : '—'}</div> },
  { key: 'employee', header: 'Employee', cell: (u) => u.employeeCode ?? '—' },
  { key: 'created', header: 'Added', cell: (u) => formatDate(u.createdAt) },
  { key: 'status', header: 'Status', cell: (u) => <Badge tone={u.isActive ? 'success' : 'neutral'}>{u.isActive ? 'Active' : 'Inactive'}</Badge> },
];

export default function UsersPage() {
  const router = useRouter();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [active, setActive] = useState<'' | 'true' | 'false'>('');
  const [createOpen, setCreateOpen] = useState(false);
  const searchTerm = useDebounce(search.trim());
  const { data, error, isLoading, mutate } = useUsers({
    pageNumber: page,
    pageSize: PAGE_SIZE,
    searchTerm: searchTerm || undefined,
    isActive: active === '' ? undefined : active === 'true',
  });

  return (
    <>
      <PageHeader
        title="Users"
        description="People who can sign in to this organization."
        actions={<Can permission={Permissions.UsersCreate}><Button onClick={() => setCreateOpen(true)}><Plus className="h-4 w-4" /> Add user</Button></Can>}
      />
      <Card>
        <div className="flex flex-wrap gap-3 border-b border-slate-200 p-4 dark:border-slate-800">
          <div className="relative min-w-60 flex-1">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <Input aria-label="Search users" placeholder="Search by name or email" className="pl-9" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
          </div>
          <Select aria-label="Filter by status" className="w-40" value={active} onChange={(e) => { setActive(e.target.value as typeof active); setPage(1); }}>
            <option value="">All</option>
            <option value="true">Active</option>
            <option value="false">Inactive</option>
          </Select>
        </div>
        <DataTable
          columns={columns}
          rows={data?.items}
          rowKey={(u) => u.uuid || String(u.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(u) => router.push(`/app/users/${u.id}`)}
          empty={<EmptyState title={searchTerm || active ? 'No users match' : 'No users yet'} />}
        />
        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={data.totalCount} onPage={setPage} />}
      </Card>
      <CreateUserModal open={createOpen} onOpenChange={setCreateOpen} onCreated={() => mutate()} />
    </>
  );
}
