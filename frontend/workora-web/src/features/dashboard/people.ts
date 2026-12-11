import type { Announcement } from '@/features/announcements/types';
import type { HolidayTypeCode } from '@/features/holidays/types';
import type { LeaveStatusCode } from '@/features/leave/types';

export interface PersonDate { employeeUuid: string; name: string; designation: string | null; photoUrl?: string | null; date: string; daysAway: number; isToday: boolean }
export interface Anniversary extends PersonDate { years: number }
export interface UpcomingHoliday { date: string; name: string; type: HolidayTypeCode; dayOfWeek: string }
export interface OutToday { employeeUuid: string; name: string; designation: string | null; reason: 'leave' | 'field'; detail: string | null }
export interface RecentLeave { uuid?: string; id?: number; leaveTypeCode: string; leaveTypeName: string; fromDate: string; toDate: string; days: number; status: LeaveStatusCode }

/** The employee dashboard's people widgets, from one call. */
export interface MyPeople {
  birthdays: PersonDate[];
  anniversaries: Anniversary[];
  holidays: UpcomingHoliday[];
  outToday: OutToday[];
  recentLeaves: RecentLeave[];
  announcements: Announcement[];
}

/** "Today", "Tomorrow" or "In 5 days". */
export function whenLabel(daysAway: number): string {
  if (daysAway <= 0) return 'Today';
  if (daysAway === 1) return 'Tomorrow';
  return `In ${daysAway} days`;
}

/** "1 year", "5 years". */
export const yearsLabel = (n: number) => `${n} ${n === 1 ? 'year' : 'years'}`;
