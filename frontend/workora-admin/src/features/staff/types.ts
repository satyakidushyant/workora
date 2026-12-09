/** The roles a Workora staff account can have; each has exactly one (FR-04.9). */
export const PlatformRoles = ['SuperAdmin', 'PlatformSupport', 'PlatformBilling'] as const;
export type PlatformRole = (typeof PlatformRoles)[number];

/** A Workora staff account. */
export interface StaffUser {
  uuid: string;
  email: string;
  firstName: string;
  lastName: string;
  role: PlatformRole | '';
  isActive: boolean;
  /** An invitation (or reset) link is still open. */
  invitationPending: boolean;
  isLockedOut: boolean;
  /** The signed-in SuperAdmin's own account, which cannot be changed here. */
  isYou: boolean;
  createdAt: string;
}

export interface InviteStaffInput {
  email: string;
  firstName: string;
  lastName: string;
  role: PlatformRole;
}

export interface StaffQuery {
  search?: string;
  isActive?: boolean;
}
