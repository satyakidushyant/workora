import { describe, expect, it } from 'vitest';
import { addDaysIso, slotText, swapActions, takesNote } from './swaps';

const slot = (startTime: string, endTime: string) => ({ shiftId: 's-1', name: 'Night', code: 'N', startTime, endTime });

describe('shift swaps', () => {
  it('writes a shift with its times', () => {
    expect(slotText(slot('09:00:00', '18:00:00'))).toBe('Night 09:00 – 18:00');
    expect(slotText(slot('21:00:00', '06:00:00'))).toBe('Night 21:00 – 06:00 (next day)');
  });

  it('adds days across months', () => {
    expect(addDaysIso('2027-02-28', 1)).toBe('2027-03-01');
    expect(addDaysIso('2027-03-01', 60)).toBe('2027-04-30');
  });

  it('lists the actions the viewer has', () => {
    const none = { canAnswer: false, canApprove: false, canReject: false, canCancel: false };
    expect(swapActions(none)).toEqual([]);
    expect(swapActions({ ...none, canAnswer: true })).toEqual(['decline', 'accept']);
    expect(swapActions({ ...none, canApprove: true, canReject: true })).toEqual(['reject', 'approve']);
    expect(swapActions({ ...none, canCancel: true })).toEqual(['cancel']);
    expect(takesNote('cancel')).toBe(false);
    expect(takesNote('reject')).toBe(true);
  });
});
