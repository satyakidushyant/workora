'use client';

import { RequirePermission } from '@workora/shared/components/access/access';
import { PageHeader } from '@workora/shared/components/ui/card';
import { Permissions } from '@workora/shared/constants/permissions';
import { AnnouncementList } from '@/features/announcements/components/announcement-list';
import { AnnouncementMessages as Msg } from '@/features/announcements/messages';

export default function AnnouncementsPage() {
  return (
    <RequirePermission permission={Permissions.AnnouncementsManage}>
      <PageHeader title={Msg.Title} description={Msg.Description} />
      <AnnouncementList />
    </RequirePermission>
  );
}
