'use client';

import { Lock, ShieldOff } from 'lucide-react';
import Link from 'next/link';
import type { ReactNode } from 'react';
import { useHasModule } from '@/hooks/useModule';
import { useHasAnyPermission, useHasPermission, useHasRole } from '@/hooks/usePermission';
import { useSessionStore } from '@/store/session.store';
import { EmptyState } from '@/components/ui/feedback';
import { Button } from '@/components/ui/button';

/** Shows children only with the permission(s). UI convenience only; the API decides. */
export function Can({ permission, anyOf, children, fallback = null }: {
  permission?: string | string[]; anyOf?: string[]; children: ReactNode; fallback?: ReactNode;
}) {
  const all = useHasPermission(...(permission ? (Array.isArray(permission) ? permission : [permission]) : []));
  const any = useHasAnyPermission(...(anyOf ?? []));
  const allowed = (permission ? all : true) && (anyOf ? any : true);
  return <>{allowed ? children : fallback}</>;
}

export function HasModule({ module, children, fallback = null }: { module: string; children: ReactNode; fallback?: ReactNode }) {
  return <>{useHasModule(module) ? children : fallback}</>;
}

export function HasRole({ role, children, fallback = null }: { role: string | string[]; children: ReactNode; fallback?: ReactNode }) {
  return <>{useHasRole(...(Array.isArray(role) ? role : [role])) ? children : fallback}</>;
}

export function PlatformOnly({ children }: { children: ReactNode }) {
  const isPlatform = useSessionStore((s) => s.me?.userType === 'platform');
  return <>{isPlatform ? children : null}</>;
}

/** Page guard: the module must be licensed. */
export function RequireModule({ module, children }: { module: string; children: ReactNode }) {
  if (!useHasModule(module)) return <NotLicensed />;
  return <>{children}</>;
}

/** Page guard: the user needs the permission. */
export function RequirePermission({ permission, children }: { permission: string; children: ReactNode }) {
  if (!useHasPermission(permission)) return <Forbidden />;
  return <>{children}</>;
}

export function NotLicensed() {
  return (
    <EmptyState
      icon={<Lock className="h-8 w-8" />}
      title="This module isn't part of your plan"
      description="Ask your organization admin to upgrade the subscription to use it."
      action={<Button variant="secondary" asChild><Link href="/app/dashboard">Back to dashboard</Link></Button>}
    />
  );
}

export function Forbidden() {
  return (
    <EmptyState
      icon={<ShieldOff className="h-8 w-8" />}
      title="You don't have access to this page"
      description="Ask your administrator for the permission if you need it."
      action={<Button variant="secondary" asChild><Link href="/app/dashboard">Back to dashboard</Link></Button>}
    />
  );
}
