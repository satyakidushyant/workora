'use client';

import { ArrowLeft } from 'lucide-react';
import Link from 'next/link';
import { use } from 'react';
import { Badge } from '@workora/shared/components/ui/badge';
import { PageHeader } from '@workora/shared/components/ui/card';
import { ErrorState, Skeleton } from '@workora/shared/components/ui/feedback';
import { LinkOutOfDate } from '@workora/shared/components/ui/link-out-of-date';
import { isUuid } from '@workora/shared/lib/ids';
import { UserAccountCard, UserCompanyAccessCard, UserProfileCard, UserRolesCard } from '@/features/users/components/user-sections';
import { RecordHistory } from '@/features/audit/components/record-history';
import { useUser } from '@/features/users/hooks/useUsers';

export default function UserDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const { data: user, error, isLoading, mutate } = useUser(id);

  if (!isUuid(id)) return <LinkOutOfDate listHref="/app/users" listLabel="Users" />;
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;
  if (isLoading || !user) return <div className="space-y-4"><Skeleton className="h-10 w-72" /><Skeleton className="h-56" /></div>;

  return (
    <>
      <Link href="/app/users" className="mb-4 inline-flex items-center gap-1 text-sm text-slate-500 hover:text-slate-700"><ArrowLeft className="h-4 w-4" /> Users</Link>
      <PageHeader
        title={user.fullName}
        description={<span className="flex items-center gap-2">{user.email} <Badge tone={user.isActive ? 'success' : 'neutral'}>{user.isActive ? 'Active' : 'Inactive'}</Badge></span>}
      />
      <div className="grid gap-6 lg:grid-cols-2">
        <UserProfileCard user={user} />
        <UserAccountCard user={user} />
        <UserRolesCard user={user} />
        <UserCompanyAccessCard user={user} />
        <RecordHistory entityName="User" entityId={user.id} className="lg:col-span-2" />
      </div>
    </>
  );
}
