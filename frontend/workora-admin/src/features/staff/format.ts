import type { BadgeTone } from '@workora/shared/components/ui/badge';
import type { StaffUser } from './types';

/** Badge colour of a platform role. */
export function roleTone(role: StaffUser['role']): BadgeTone {
  if (role === 'SuperAdmin') return 'danger';
  if (role === 'PlatformSupport') return 'info';
  return 'neutral';
}

/** First and last name, or the email when both are blank. */
export function staffName(u: Pick<StaffUser, 'firstName' | 'lastName' | 'email'>): string {
  const name = `${u.firstName} ${u.lastName}`.trim();
  return name || u.email;
}

/** The actions the signed-in SuperAdmin can take on an account. */
export function staffActions(u: Pick<StaffUser, 'isYou' | 'isActive'>): ('role' | 'deactivate' | 'activate' | 'resend')[] {
  if (u.isYou) return [];
  return u.isActive ? ['role', 'resend', 'deactivate'] : ['activate'];
}
