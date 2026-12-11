import { describe, expect, it } from 'vitest';
import { announcementState } from './format';

describe('announcement state', () => {
  it('is live between its dates, inclusive', () => {
    expect(announcementState({ startsOn: '2026-12-11', endsOn: '2026-12-11' }, '2026-12-11')).toBe('live');
    expect(announcementState({ startsOn: '2026-12-01', endsOn: null }, '2027-05-01')).toBe('live');
  });
  it('is scheduled before and ended after', () => {
    expect(announcementState({ startsOn: '2026-12-12', endsOn: null }, '2026-12-11')).toBe('scheduled');
    expect(announcementState({ startsOn: '2026-12-01', endsOn: '2026-12-10' }, '2026-12-11')).toBe('ended');
  });
});
