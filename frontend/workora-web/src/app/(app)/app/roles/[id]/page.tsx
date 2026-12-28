'use client';

import { ArrowLeft, Copy, Pencil, Trash2 } from 'lucide-react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { use, useEffect, useMemo, useState } from 'react';
import { useSWRConfig } from 'swr';
import { Can } from '@workora/shared/components/access/access';
import { Badge } from '@workora/shared/components/ui/badge';
import { Button } from '@workora/shared/components/ui/button';
import { Card, CardBody, CardHeader, PageHeader } from '@workora/shared/components/ui/card';
import { ConfirmModal } from '@workora/shared/components/ui/confirm-modal';
import { Alert, ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { Permissions } from '@workora/shared/constants/permissions';
import { isUuid } from '@workora/shared/lib/ids';
import { PermissionMatrix } from '@/features/roles/components/permission-matrix';
import { RoleFormModal } from '@/features/roles/components/role-form-modal';
import { usePermissionCatalog, useRole } from '@/features/roles/hooks/useRoles';
import { roleErrorMessage, RoleMessages } from '@/features/roles/messages';
import { rolesService } from '@/features/roles/services/roles.service';
import type { ModulePermissions, Permission } from '@/features/roles/types';
import { useHasPermission } from '@workora/shared/hooks/usePermission';
import { useTenantUuid } from '@/hooks/useTenantUuid';
import { toast } from '@workora/shared/store/toast.store';

/** Groups a role's own permissions when the user may not read the full catalog. */
function groupByModule(perms: Permission[]): ModulePermissions[] {
  const map = new Map<string, Permission[]>();
  for (const p of perms) map.set(p.module, [...(map.get(p.module) ?? []), p]);
  return [...map].map(([module, permissions]) => ({ module, permissions }));
}

export default function RoleDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id: roleId } = use(params);
  const router = useRouter();
  const tenant = useTenantUuid();
  const { mutate: mutateGlobal } = useSWRConfig();
  const canManage = useHasPermission(Permissions.RolesManagePermissions);
  const canReadCatalog = useHasPermission(Permissions.PermissionsView);
  const { data: role, error, isLoading, mutate } = useRole(roleId);
  const { data: catalog } = usePermissionCatalog(canReadCatalog);

  const current = useMemo(() => new Set(role?.permissions.map((p) => p.id) ?? []), [role]);
  const [selected, setSelected] = useState<Set<string>>(current);
  useEffect(() => setSelected(new Set(current)), [current]);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [editOpen, setEditOpen] = useState(false);
  const [cloneOpen, setCloneOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const refreshLists = () => mutateGlobal((key) => Array.isArray(key) && key[0] === 't' && key[1] === tenant && ['roles', 'role', 'users', 'user'].includes(key[2]));

  if (!isUuid(roleId)) return <LinkOutOfDate listHref="/app/roles" listLabel="Roles" />;
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !role) return <div className="space-y-4"><Skeleton className="h-10 w-72" /><Skeleton className="h-96" /></div>;

  const editable = !role.isSystemRole;
  const readOnly = !editable || !canManage || saving;
  const dirty = selected.size !== current.size || [...selected].some((pid) => !current.has(pid));
  const matrix = canReadCatalog && catalog ? catalog : groupByModule(role.permissions);

  const save = async () => {
    setSaving(true);
    setSaveError(null);
    try {
      await rolesService.setPermissions(role.id, [...selected]);
      toast.success(RoleMessages.PermissionsSaved, RoleMessages.UsersGetThemAtTheir);
      await mutate();
      await refreshLists();
    } catch (e) {
      setSaveError(roleErrorMessage(e));
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <Link href="/app/roles" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Roles</Link>
      <PageHeader
        title={role.name}
        description={
          <span className="flex flex-wrap items-center gap-2">
            {role.isSystemRole && <Badge>System</Badge>}
            {role.description ?? 'No description'} · {role.userCount} user{role.userCount === 1 ? '' : 's'}
          </span>
        }
        actions={
          <>
            {editable && <Can permission={Permissions.RolesUpdate}><Button variant="secondary" onClick={() => setEditOpen(true)}><Pencil className="h-4 w-4" /> Rename</Button></Can>}
            <Can permission={Permissions.RolesCreate}><Button variant="secondary" onClick={() => setCloneOpen(true)}><Copy className="h-4 w-4" /> Clone</Button></Can>
            {editable && (
              <Can permission={Permissions.RolesDelete}>
                <Button variant="danger" disabled={role.userCount > 0} title={role.userCount > 0 ? 'Remove the role from its users first' : undefined} onClick={() => setDeleteOpen(true)}>
                  <Trash2 className="h-4 w-4" /> Delete
                </Button>
              </Can>
            )}
          </>
        }
      />

      {role.isSystemRole && <div className="mb-6"><Alert tone="info" title="System roles are managed by Workora">Clone this role to change its permissions.</Alert></div>}

      <Card>
        <CardHeader
          title="Permissions"
          description={`${selected.size} selected`}
          actions={!readOnly || saving ? (
            <>
              {dirty && <Button size="sm" variant="ghost" onClick={() => setSelected(new Set(current))}>Undo</Button>}
              <Button size="sm" disabled={!dirty} loading={saving} onClick={save}>Save permissions</Button>
            </>
          ) : undefined}
        />
        <CardBody>
          {saveError && <div className="mb-4"><Alert tone="danger" title={saveError} /></div>}
          <PermissionMatrix catalog={matrix} selected={selected} onChange={setSelected} readOnly={readOnly} />
        </CardBody>
      </Card>

      <RoleFormModal
        open={editOpen}
        onOpenChange={setEditOpen}
        title="Rename role"
        submitLabel="Save"
        initial={{ name: role.name, description: role.description ?? '' }}
        onSubmit={async (v) => {
          await rolesService.update(role.id, { name: v.name, description: v.description ?? null });
          toast.success(RoleMessages.RoleUpdated);
          await mutate();
          await refreshLists();
        }}
      />
      <RoleFormModal
        open={cloneOpen}
        onOpenChange={setCloneOpen}
        title={`Clone ${role.name}`}
        description="Creates a new role with the same permissions, which you can then change."
        submitLabel="Clone role"
        initial={{ name: `${role.name} (copy)`, description: role.description ?? '' }}
        onSubmit={async (v) => {
          const copy = await rolesService.clone(role.id, v.name, v.description);
          toast.success(RoleMessages.RoleCloned);
          await refreshLists();
          router.push(`/app/roles/${copy.id}`);
        }}
      />
      <ConfirmModal
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        title={`Delete ${role.name}?`}
        description="The role is removed for good. This can’t be undone."
        confirmLabel="Delete role"
        danger
        onConfirm={async () => {
          try {
            await rolesService.remove(role.id);
          } catch (e) {
            toast.error(RoleMessages.CouldNotDeleteRole, roleErrorMessage(e));
            throw e;
          }
          toast.success(RoleMessages.RoleDeleted);
          await refreshLists();
          router.push('/app/roles');
        }}
      />
    </>
  );
}
