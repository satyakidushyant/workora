/** Email kinds (server EmailKind). */
export const EmailKinds = { PasswordReset: 1, Welcome: 2, OfferLetter: 3, Notification: 4, Test: 5 } as const;
export type EmailKindCode = (typeof EmailKinds)[keyof typeof EmailKinds];

/** Email status (server EmailStatus). */
export const EmailStatuses = { Pending: 1, Sent: 2, Failed: 3 } as const;
export type EmailStatusCode = (typeof EmailStatuses)[keyof typeof EmailStatuses];

/** How emails leave this Workora: Smtp, Pickup (written to a folder) or Log (not delivered). */
export type EmailDelivery = 'Smtp' | 'Pickup' | 'Log' | string;

export interface EmailSettings {
  fromName: string | null;
  replyTo: string | null;
  defaultFromName: string;
  defaultReplyTo: string | null;
  delivery: EmailDelivery;
}

export interface EmailTemplate {
  kind: EmailKindCode;
  name: string;
  description: string;
  subject: string;
  body: string;
  isCustom: boolean;
  defaultSubject: string;
  defaultBody: string;
  placeholders: string[];
  needsLink: boolean;
  updatedAt: string | null;
}

export interface EmailPreview {
  subject: string;
  html: string;
  text: string;
  fromName: string;
  replyTo: string | null;
}

export interface OutboundEmail {
  id: number;
  kind: EmailKindCode;
  to: string;
  toName: string | null;
  subject: string;
  status: EmailStatusCode;
  attempts: number;
  queuedAt: string;
  sentAt: string | null;
  nextAttemptAt: string | null;
  lastError: string | null;
  canRetry: boolean;
}

export interface OutboundEmailPage {
  items: OutboundEmail[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface EmailQuery {
  status?: EmailStatusCode;
  searchTerm?: string;
  pageNumber: number;
  pageSize: number;
}
