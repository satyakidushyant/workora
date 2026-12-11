import type { Announcement } from './types';

export type AnnouncementState = 'live' | 'scheduled' | 'ended';

/** Where an announcement stands on a given day ("yyyy-MM-dd"). */
export function announcementState(a: Pick<Announcement, 'startsOn' | 'endsOn'>, today: string): AnnouncementState {
  if (a.startsOn > today) return 'scheduled';
  if (a.endsOn && a.endsOn < today) return 'ended';
  return 'live';
}
