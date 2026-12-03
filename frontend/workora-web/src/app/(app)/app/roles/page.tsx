'use client';

import { Plus } from 'lucide-react';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { Can } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, PageHeader } from '@workora/shared/components/ui/card';
import { DataTable, type Column } from '@workora/shared/components/ui/data-table';
import { Permissions } from '@workora/shared/constants/permissions';
import { RoleFormModal } from '@/features/roles/components/role-form-modal';
import { useRoles } from '@/features/roles/hooks/useRoles';
import { rolesService } from '@/features/roles/services/roles.service';
import type { Role } from '@/features/roles/types';
import { formatNumber } from '@workora/shared/lib/utils';
import { toast } from '@workora/shared/store/toast.store';
import { RoleMessages } from '@/features/roles/messages';

const columns: Column<Role>[] = [
  {
    key: 'name',
    header: 'Role',
    cell: (r) => (
      <div>
        <p className="flex items-center gap-1.5 font-medium text-slate-900 dark:text-slate-100">{r.name}{r.isSystemRole && <Badge>System</Badge>}</p>
        {r.description && <p className="line-clamp-1 text-xs text-slate-500">{r.description}</p>}
      </div>
    ),
  },
  { key: 'permissions', header: 'Permissions', cell: (r) => formatNumber(r.permissionCount), className: 'text-right tabular-nums' },
  { key: 'users', header: 'Users', cell: (r) => formatNumber(r.userCount), className: 'text-right tabular-nums' },
];

export default function RolesPage() {
  const router = useRouter();
  const { data, error, isLoading, mutate } = useRoles();
  const [createOpen, setCreateOpen] = useState(false);

  return (
    <>
      <PageHeader
        title="Roles"
        description="Bundles of permissions you give to users. System roles are fixed; clone one to customise it."
        actions={<Can permission={Permissions.RolesCreate}><Button onClick={() => setCreateOpen(true)}><Plus className="h-4 w-4" /> New role</Button></Can>}
      />
      <Card>
        <DataTable
          columns={columns}
          rows={data}
          rowKey={(r) => String(r.id)}
          loading={isLoading}
          error={error?.message}
          onRetry={() => mutate()}
          onRowClick={(r) => router.push(`/app/roles/${r.id}`)}
        />
      </Card>
      <RoleFormModal
        open={createOpen}
        onOpenChange={setCreateOpen}
        title="New role"
        description="Create the role, then choose its permissions."
        submitLabel="Create role"
        onSubmit={async (v) => {
          const role = await rolesService.create(v);
          toast.success(RoleMessages.RoleCreated);
          await mutate();
          router.push(`/app/roles/${role.id}`);
        }}
      />
    </>
  );
}
