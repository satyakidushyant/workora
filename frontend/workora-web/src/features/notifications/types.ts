/** Kind of notification; decides its icon and colour. Matches the API's NotificationType. */
export const NotificationType = { Info: 1, Warning: 2, Success: 3, Alert: 4 } as const;
export type NotificationTypeCode = (typeof NotificationType)[keyof typeof NotificationType];

export interface NotificationItem {
  id: number;
  title: string;
  message: string;
  type: NotificationTypeCode;
  actionUrl: string | null;
  isRead: boolean;
  readAt: string | null;
  createdAt: string;
}

export interface NotificationPage {
  items: NotificationItem[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  unreadCount: number;
}

export interface NotificationQuery {
  unreadOnly?: boolean;
  pageNumber?: number;
  pageSize?: number;
}
