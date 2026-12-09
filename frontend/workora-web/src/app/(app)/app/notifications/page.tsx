'use client';

import { PageHeader } from '@workora/shared/components/ui/card';
import { NotificationList } from '@/features/notifications/components/notification-list';
import { NotificationMessages as Msg } from '@/features/notifications/messages';
import { PushCard } from '@/features/push/components/push-card';

export default function NotificationsPage() {
  return (
    <div className="space-y-6">
      <PageHeader title={Msg.Title} description={Msg.Description} />
      <PushCard />
      <NotificationList />
    </div>
  );
}
