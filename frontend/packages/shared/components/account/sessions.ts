/** One signed-in device of the current user (FR-03.6). */
export interface UserSession {
  /** The session's uuid. */
  id: string;
  createdByIp: string | null;
  createdByUserAgent: string | null;
  device: string;
  signedInAt: string;
  lastActiveAt: string;
  expiresAt: string;
  isCurrent: boolean;
}

/** "just now", "5 min ago", "3 h ago", "2 days ago", or the date for older ones. */
export function ago(iso: string, now = new Date()): string {
  const ms = now.getTime() - new Date(iso).getTime();
  const min = Math.floor(ms / 60_000);
  if (min < 1) return 'just now';
  if (min < 60) return `${min} min ago`;
  const h = Math.floor(min / 60);
  if (h < 24) return `${h} h ago`;
  const d = Math.floor(h / 24);
  if (d < 7) return `${d} ${d === 1 ? 'day' : 'days'} ago`;
  return new Date(iso).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' });
}

/** This device first, then the most recently active. */
export const sortSessions = (list: UserSession[]) =>
  [...list].sort((a, b) => Number(b.isCurrent) - Number(a.isCurrent) || b.lastActiveAt.localeCompare(a.lastActiveAt));

/** Phone icon for phones and tablets, computer otherwise. */
export const isMobile = (s: UserSession) => /iphone|ipad|android|mobile/i.test(`${s.device} ${s.createdByUserAgent ?? ''}`);
