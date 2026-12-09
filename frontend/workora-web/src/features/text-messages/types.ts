/** What a text is for (server SmsKind). */
export const SmsKinds = { Notification: 1, Test: 2 } as const;
export type SmsKindCode = (typeof SmsKinds)[keyof typeof SmsKinds];

/** Where a text is (server SmsStatus). */
export const SmsStatuses = { Pending: 1, Sent: 2, Failed: 3 } as const;
export type SmsStatusCode = (typeof SmsStatuses)[keyof typeof SmsStatuses];

/** How texts leave this Workora: Http (a text message service), Folder (files, for testing) or Log (not delivered). */
export type SmsDelivery = 'Http' | 'Folder' | 'Log' | string;

export interface SmsStatus {
  enabled: boolean;
  delivery: SmsDelivery;
  employees: number;
  employeesWithNumber: number;
}

export interface OutboundSms {
  id: number;
  kind: SmsKindCode;
  to: string;
  toName: string | null;
  title: string;
  status: SmsStatusCode;
  attempts: number;
  queuedAt: string;
  sentAt: string | null;
  nextAttemptAt: string | null;
  lastError: string | null;
  canRetry: boolean;
}

export interface OutboundSmsPage {
  items: OutboundSms[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface SmsQuery {
  status?: SmsStatusCode;
  searchTerm?: string;
  pageNumber: number;
  pageSize: number;
}
