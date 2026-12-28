/** What a notice is about (FR-37.5); it sets how the notification looks. */
export const BroadcastKind = { 1: 'Information', 2: 'Maintenance', 3: 'Important' } as const;
export type BroadcastKindCode = 1 | 2 | 3;

export interface BroadcastOrganization {
  /** Null once the organization has been removed from Workora. */
  id: string | null;
  name: string;
}

export interface Broadcast {
  id: string;
  title: string;
  message: string;
  kind: BroadcastKindCode;
  allOrganizations: boolean;
  organizations: BroadcastOrganization[];
  sendEmail: boolean;
  recipientCount: number;
  emailCount: number;
  sentAt: string;
  sentByName: string;
}

export interface BroadcastAudience {
  organizations: number;
  admins: number;
  withEmail: number;
  withoutAdmins: number;
}

export interface SendBroadcastInput {
  title: string;
  message: string;
  kind: BroadcastKindCode;
  allOrganizations: boolean;
  organizationUuids: string[];
  sendEmail: boolean;
}

/** An organization chosen for a notice. */
export interface ChosenOrganization {
  uuid: string;
  name: string;
  code: string;
}
